using System.Collections.Generic;
using PostSteel.Core.Logging;
using PostSteel.Features.Furnace.Application;
using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace PostSteel.Features.Furnace.Infrastructure;

public sealed class FurnaceThermalServerRegistry
{
    private const string SaveKey = "poststeel-furnace-thermal-v1";
    private const string ChannelName = "poststeel-furnace";

    private readonly ICoreServerAPI _sapi;
    private readonly ICrucibleFurnaceStructureValidator _structureValidator;
    private readonly IFurnaceProcessService _processService = new FurnaceProcessService();

    private readonly Dictionary<string, FurnaceServerCell> _cells = new();
    private readonly Dictionary<string, BlockPos> _playerMonitorAnchor = new();

    private IServerNetworkChannel? _channel;
    private long _tickListenerId;

    public FurnaceThermalServerRegistry(ICoreServerAPI sapi, ICrucibleFurnaceStructureValidator structureValidator)
    {
        _sapi = sapi;
        _structureValidator = structureValidator;
    }

    public void Start()
    {
        _channel = _sapi.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<FurnaceSubscribePacket>()
            .RegisterMessageType<FurnaceTempSnapshotPacket>()
            .SetMessageHandler<FurnaceSubscribePacket>(OnSubscribe);

        _sapi.Event.SaveGameLoaded += OnSaveGameLoaded;
        _sapi.Event.GameWorldSave += OnGameWorldSave;
        _tickListenerId = _sapi.Event.RegisterGameTickListener(OnServerTick, 1000);
    }

    public void Dispose()
    {
        if (_tickListenerId != 0)
        {
            _sapi.Event.UnregisterGameTickListener(_tickListenerId);
            _tickListenerId = 0;
        }

        _sapi.Event.SaveGameLoaded -= OnSaveGameLoaded;
        _sapi.Event.GameWorldSave -= OnGameWorldSave;
    }

    private void OnSaveGameLoaded()
    {
        Load();
    }

    private void OnGameWorldSave()
    {
        Save();
    }

    public void Load()
    {
        FurnaceThermalSaveBlob blob = _sapi.WorldManager.SaveGame.GetData(SaveKey, new FurnaceThermalSaveBlob());
        if (blob.Entries.Count == 0)
        {
            return;
        }

        _cells.Clear();
        foreach (FurnaceThermalEntry e in blob.Entries)
        {
            BlockPos anchor = new(e.X, e.Y, e.Z);
            FurnaceServerCell cell = CreateCell(anchor);
            cell.Metrics.TemperatureCelsius = e.TemperatureC;
            _cells[PosKey(anchor)] = cell;
        }

        PostSteelLog.Info("Loaded {0} furnace thermal cell(s) from save.", _cells.Count);
    }

    public void Save()
    {
        FurnaceThermalSaveBlob blob = new();
        foreach (FurnaceServerCell cell in _cells.Values)
        {
            blob.Entries.Add(new FurnaceThermalEntry
            {
                X = cell.Anchor.X,
                Y = cell.Anchor.Y,
                Z = cell.Anchor.Z,
                TemperatureC = cell.Metrics.TemperatureCelsius
            });
        }

        _sapi.WorldManager.SaveGame.StoreData(SaveKey, blob);
    }

    private void OnServerTick(float dt)
    {
        double dtSeconds = System.Math.Min(dt, 4f);
        if (dtSeconds <= 0)
        {
            return;
        }

        List<string> keys = new(_cells.Keys);
        foreach (string key in keys)
        {
            if (!_cells.TryGetValue(key, out FurnaceServerCell? cell))
            {
                continue;
            }

            StructureValidationResult validation = _structureValidator.Validate(_sapi.World.BlockAccessor, cell.Anchor);
            bool structureOk = validation.IsValid;
            bool fuel = false;
            bool doorOpen = false;

            if (structureOk && validation.Facing is BlockFacing facing)
            {
                fuel = FurnaceWorldProbe.IsBurningFuelInCrucibleColumn(_sapi.World.BlockAccessor, cell.Anchor);
                BlockPos hatch = FurnaceLayout.HatchFromAnchor(cell.Anchor, facing);
                doorOpen = FurnaceWorldProbe.IsCokeHatchOpened(_sapi.World.BlockAccessor, hatch);
            }

            FurnaceThermalInputs inputs = new()
            {
                StructureValid = structureOk,
                IsFuelBurning = fuel,
                DoorOpened = doorOpen
            };

            _processService.Tick(cell.Metrics, dtSeconds, inputs);
            cell.Metrics.LastTickGameHours = _sapi.World.Calendar.TotalHours;
        }

        foreach (IPlayer worldPlayer in _sapi.World.AllOnlinePlayers)
        {
            if (worldPlayer is not IServerPlayer serverPlayer)
            {
                continue;
            }

            if (!_playerMonitorAnchor.TryGetValue(serverPlayer.PlayerUID, out BlockPos? monitorAnchor))
            {
                continue;
            }

            if (monitorAnchor == null)
            {
                continue;
            }

            SendSnapshot(serverPlayer, monitorAnchor);
        }
    }

    private void OnSubscribe(IServerPlayer fromPlayer, FurnaceSubscribePacket packet)
    {
        if (_channel == null)
        {
            return;
        }

        if (!packet.Active)
        {
            _playerMonitorAnchor.Remove(fromPlayer.PlayerUID);
            PostSteelLog.Debug("Furnace monitor off for player {0}.", fromPlayer.PlayerUID);
            return;
        }

        BlockPos anchor = new(packet.X, packet.Y, packet.Z);
        StructureValidationResult validation = _structureValidator.Validate(_sapi.World.BlockAccessor, anchor);
        if (!validation.IsValid)
        {
            PostSteelLog.Debug("Furnace subscribe rejected: invalid structure at {0}.", PostSteelLog.Pos(anchor));
            return;
        }

        EnsureCell(anchor);
        _playerMonitorAnchor[fromPlayer.PlayerUID] = anchor.Copy();
        SendSnapshot(fromPlayer, anchor);
        PostSteelLog.Debug("Furnace monitor on for player {0} at anchor {1}.", fromPlayer.PlayerUID, PostSteelLog.Pos(anchor));
    }

    private void SendSnapshot(IServerPlayer player, BlockPos anchor)
    {
        if (_channel == null)
        {
            return;
        }

        string key = PosKey(anchor);
        if (!_cells.TryGetValue(key, out FurnaceServerCell? cell))
        {
            return;
        }

        FurnaceTempSnapshotPacket snapshot = new()
        {
            X = anchor.X,
            Y = anchor.Y,
            Z = anchor.Z,
            TemperatureC = cell.Metrics.TemperatureCelsius,
            HeatInput = cell.Metrics.HeatInput,
            HeatLoss = cell.Metrics.HeatLoss,
            IsFuelBurning = cell.Metrics.IsFuelBurning,
            DoorOpened = cell.Metrics.DoorOpened
        };

        _channel.SendPacket(snapshot, player);
    }

    private void EnsureCell(BlockPos anchor)
    {
        string key = PosKey(anchor);
        if (_cells.ContainsKey(key))
        {
            return;
        }

        FurnaceServerCell cell = CreateCell(anchor.Copy());
        _processService.Reset(cell.Metrics);
        _cells[key] = cell;
    }

    private static FurnaceServerCell CreateCell(BlockPos anchor)
    {
        return new FurnaceServerCell { Anchor = anchor };
    }

    private static string PosKey(BlockPos p)
    {
        return $"{p.X}|{p.Y}|{p.Z}";
    }

    private sealed class FurnaceServerCell
    {
        public BlockPos Anchor { get; init; } = null!;

        public FurnaceMetrics Metrics { get; } = new();
    }
}
