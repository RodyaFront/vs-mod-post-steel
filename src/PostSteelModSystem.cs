using System;
using PostSteel.Core.Logging;
using PostSteel.Features.Furnace.Application;
using PostSteel.Features.Furnace.Domain;
using PostSteel.Features.Furnace.Infrastructure;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace PostSteel;

public sealed class PostSteelModSystem : ModSystem
{
    private const long ProjectionDebounceMs = 250;
    private const string FurnaceChannelName = "poststeel-furnace";

    private FurnaceProjectionController? _projectionController;
    private FurnaceBurnFxController? _burnFxController;
    private ICoreClientAPI? _clientApi;
    private IClientNetworkChannel? _clientFurnaceChannel;
    private FurnaceThermalServerRegistry? _thermalRegistry;

    private readonly ICrucibleFurnaceStructureValidator _structureValidator = new CrucibleFurnaceStructureValidator();
    private long _temperatureTickListenerId;
    private long _fxTickListenerId;
    private long _lastProjectionTriggerAtMs;
    private bool _isTemperatureMonitorActive;
    private BlockPos? _monitoredAnchor;
    private FurnaceTempSnapshotPacket? _lastTempSnapshot;

    public override void StartPre(ICoreAPI api)
    {
        base.StartPre(api);
        PostSteelLog.Initialize(api);
        api.RegisterBlockEntityClass("PostSteel:BlockEntityCrucibleFurnace", typeof(BlockEntityCrucibleFurnace));
        PostSteelLog.Info("Mod bootstrap loaded.");
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        _thermalRegistry = new FurnaceThermalServerRegistry(api, new CrucibleFurnaceStructureValidator());
        _thermalRegistry.Start();
        PostSteelLog.Info("Server thermal registry started.");
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        _clientApi = api;
        _projectionController = new FurnaceProjectionController(api, new CrucibleFurnaceStructureValidator());
        _burnFxController = new FurnaceBurnFxController(api, new CrucibleFurnaceStructureValidator());
        RegisterClientFurnaceChannel(api);
        _temperatureTickListenerId = api.Event.RegisterGameTickListener(OnTemperatureTick, 1000);
        _fxTickListenerId = api.Event.RegisterGameTickListener(OnFxTick, 200);
        api.Event.MouseDown += OnClientMouseDown;
        PostSteelLog.Info("Client side initialized. Projection controller ready.");
    }

    private void RegisterClientFurnaceChannel(ICoreClientAPI api)
    {
        try
        {
            _clientFurnaceChannel = api.Network
                .RegisterChannel(FurnaceChannelName)
                .RegisterMessageType<FurnaceSubscribePacket>()
                .RegisterMessageType<FurnaceTempSnapshotPacket>()
                .SetMessageHandler<FurnaceTempSnapshotPacket>(OnTempSnapshotFromServer);
        }
        catch (Exception ex)
        {
            _clientFurnaceChannel = null;
            PostSteelLog.Warn("Furnace client network channel unavailable (temperature HUD disabled): {0}", ex.Message);
        }
    }

    private void OnTempSnapshotFromServer(FurnaceTempSnapshotPacket packet)
    {
        if (_monitoredAnchor == null || !AnchorsEqual(_monitoredAnchor, packet))
        {
            return;
        }

        _lastTempSnapshot = packet;
    }

    public void ToggleFurnaceProjection(BlockPos hatchPos, BlockFacing hatchFacing)
    {
        PostSteelLog.Debug("Projection toggle requested from hatch at {0}, hatchFacing={1}.", PostSteelLog.Pos(hatchPos), hatchFacing.Code);
        ProjectionToggleResult result = _projectionController?.ToggleFromHatch(hatchPos, hatchFacing) ?? default;
        if (_clientApi?.World.Player?.Entity == null || !_clientApi.World.Player.Entity.Alive)
        {
            return;
        }

        if (!result.IsActive)
        {
            StopTemperatureMonitor();
            return;
        }

        int mismatchCount = result.MissingCount + result.WrongCount;
        if (mismatchCount <= 0)
        {
            StartTemperatureMonitor(hatchPos, hatchFacing);
            return;
        }

        string message = Lang.Get("Structure is not complete, {0} blocks are missing or wrong!", mismatchCount);
        _clientApi?.TriggerIngameError(this, "poststeel-structure-incomplete", message);
        StopTemperatureMonitor();
    }

    public override void Dispose()
    {
        PostSteelLog.Debug("Disposing mod system.");
        if (_clientApi != null)
        {
            _clientApi.Event.MouseDown -= OnClientMouseDown;
        }

        if (_clientApi != null && _temperatureTickListenerId != 0)
        {
            _clientApi.Event.UnregisterGameTickListener(_temperatureTickListenerId);
            _temperatureTickListenerId = 0;
        }

        if (_clientApi != null && _fxTickListenerId != 0)
        {
            _clientApi.Event.UnregisterGameTickListener(_fxTickListenerId);
            _fxTickListenerId = 0;
        }

        _thermalRegistry?.Dispose();
        _thermalRegistry = null;

        _projectionController?.Dispose();
        _projectionController = null;
        _burnFxController = null;
        _clientFurnaceChannel = null;
        _clientApi = null;
        base.Dispose();
    }

    private void OnClientMouseDown(MouseEvent e)
    {
        if (_clientApi == null || e.Button != EnumMouseButton.Right)
        {
            return;
        }

        if (_clientApi.World.Player is not IClientPlayer player || player.Entity?.Controls == null)
        {
            return;
        }

        if (!player.Entity.Controls.Sneak)
        {
            return;
        }

        _clientApi.Event.RegisterCallback(_ => TryFurnaceProjectionFromCokeDoorSelection(), 1);
    }

    private void TryFurnaceProjectionFromCokeDoorSelection()
    {
        if (_clientApi == null)
        {
            return;
        }

        if (_clientApi.World.Player is not IClientPlayer player)
        {
            return;
        }

        long now = _clientApi.ElapsedMilliseconds;
        if (now - _lastProjectionTriggerAtMs < ProjectionDebounceMs)
        {
            return;
        }

        BlockSelection? sel = player.CurrentBlockSelection;
        if (sel == null)
        {
            return;
        }

        BlockPos selPos = sel.Position;
        Block block = _clientApi.World.BlockAccessor.GetBlock(selPos);
        string path = block.Code?.Path ?? string.Empty;
        bool isClosedDoor = path.StartsWith("cokeovendoor-closed-", System.StringComparison.Ordinal);
        bool isOpenedDoor = path.StartsWith("cokeovendoor-opened-", System.StringComparison.Ordinal);
        if (!isClosedDoor && !isOpenedDoor)
        {
            return;
        }

        BlockFacing facing = ResolveFacing(block, path);
        PostSteelLog.Debug(
            "Projection shortcut: pos={0}, block={1}, facing={2}.",
            PostSteelLog.Pos(selPos),
            block.Code?.ToString() ?? "<null>",
            facing.Code);

        _lastProjectionTriggerAtMs = now;
        ToggleFurnaceProjection(selPos, facing);
    }

    private static BlockFacing ResolveFacing(Block block, string path)
    {
        if (block.Variant != null && block.Variant.TryGetValue("side", out string? sideCode))
        {
            BlockFacing? byVariant = BlockFacing.FromCode(sideCode);
            if (byVariant != null)
            {
                return byVariant;
            }
        }

        int lastDash = path.LastIndexOf('-');
        if (lastDash >= 0 && lastDash < path.Length - 1)
        {
            string side = path[(lastDash + 1)..];
            BlockFacing? byPath = BlockFacing.FromCode(side);
            if (byPath != null)
            {
                return byPath;
            }
        }

        return BlockFacing.SOUTH;
    }

    private void StartTemperatureMonitor(BlockPos hatchPos, BlockFacing hatchFacing)
    {
        BlockFacing structureFacing = hatchFacing.Opposite;
        BlockPos anchor = FurnaceLayout.AnchorFromHatch(hatchPos, structureFacing);
        _isTemperatureMonitorActive = true;
        _monitoredAnchor = anchor.Copy();
        _lastTempSnapshot = null;

        FurnaceSubscribePacket subscribe = new()
        {
            X = anchor.X,
            Y = anchor.Y,
            Z = anchor.Z,
            Active = true
        };
        _clientFurnaceChannel?.SendPacket(subscribe);

        _burnFxController?.SetEffectAnchor(_monitoredAnchor);
        _clientApi?.ShowChatMessage("[PostSteel] Temperature monitor started (server).");
    }

    private void StopTemperatureMonitor()
    {
        if (_isTemperatureMonitorActive && _monitoredAnchor != null)
        {
            FurnaceSubscribePacket subscribe = new()
            {
                X = _monitoredAnchor.X,
                Y = _monitoredAnchor.Y,
                Z = _monitoredAnchor.Z,
                Active = false
            };
            _clientFurnaceChannel?.SendPacket(subscribe);
        }

        if (_isTemperatureMonitorActive)
        {
            _clientApi?.ShowChatMessage("[PostSteel] Temperature monitor stopped.");
        }

        _isTemperatureMonitorActive = false;
        _monitoredAnchor = null;
        _lastTempSnapshot = null;
        _burnFxController?.SetEffectAnchor(null);
    }

    private void OnTemperatureTick(float dt)
    {
        if (!_isTemperatureMonitorActive || _clientApi == null || _monitoredAnchor == null)
        {
            return;
        }

        BlockFacing? facing = ResolveValidFacing(_monitoredAnchor);
        if (facing == null)
        {
            _clientApi.ShowChatMessage("[PostSteel] Furnace invalid, monitor stopped.");
            StopTemperatureMonitor();
            return;
        }

        FurnaceTempSnapshotPacket? snap = _lastTempSnapshot;
        if (snap == null)
        {
            _clientApi.ShowChatMessage("[PostSteel] Waiting for server temperature…");
            return;
        }

        _clientApi.ShowChatMessage(
            $"[PostSteel] Upper temp: {(int)snap.TemperatureC} C (Qin={snap.HeatInput:0}, Qloss={snap.HeatLoss:0}, fuel={snap.IsFuelBurning}, doorOpen={snap.DoorOpened})");
    }

    private void OnFxTick(float dt)
    {
        _burnFxController?.OnClientFxTick(dt, _lastTempSnapshot);
    }

    private BlockFacing? ResolveValidFacing(BlockPos anchorPos)
    {
        if (_clientApi == null)
        {
            return null;
        }

        StructureValidationResult r = _structureValidator.Validate(_clientApi.World.BlockAccessor, anchorPos);
        return r.IsValid ? r.Facing : null;
    }

    private static bool AnchorsEqual(BlockPos anchor, FurnaceTempSnapshotPacket packet)
    {
        return anchor.X == packet.X && anchor.Y == packet.Y && anchor.Z == packet.Z;
    }
}
