# Post Steel Mod Research

## Background

This project shifts focus from UI/HUD modding to gameplay content modding:
- new items,
- new processing mechanics,
- and new progression after blister steel.

Primary design target: introduce progression above blister steel with a candidate material called **crucible steel**.

## Core Idea

Add a new multiblock furnace with two sections:

1. **Crucible chamber**
   - Holds a new crucible type (insulated crucible concept).
   - Used to blend steel with carbon sources and additives.

2. **Heating operator section**
   - Controls heat input and process operation.
   - Detailed mechanics are still under research.

## Smelting Concept (Current Draft)

Inside the crucible, player mixes steel with potential inputs:
- charcoal,
- leaves,
- wood,
- organic materials,
- glass (situational),
- flux,
- mineral additives.

Process requirements:
- maintain extreme temperatures in the **1300-1500 C** range,
- hold temperature long enough for steel in crucible to become fully liquid.

## Output Concept

After successful smelting and cooling:
- player breaks the crucible,
- receives a metallic "puck/disc" intermediate product.

This intermediate item then needs additional processing to become usable material.

## Open Design Questions

1. How to implement the second section (heating operator) in a balanced, interactive way?
2. What exact temperature control gameplay is interesting but not tedious?
3. How should fuel quality and additive quality affect final result?
4. What is the balanced processing chain for the metallic puck/disc after crucible break?
5. How much risk/failure chance should exist (overheat, contamination, cracking, low carbon uptake)?

## Next Research Directions

- Study historically inspired crucible steel workflows and adapt to Vintage Story gameplay pacing.
- Define full progression loop:
  - blister steel -> crucible steel intermediate -> final high-tier products.
- Prototype 2-3 post-smelt processing options for the puck/disc:
  - reforging chain,
  - heat treatment sequence,
  - grinding/refining + forging combo.
- Define how this system interacts with existing anvil/forge and bloomery/blast workflows.

## Working Assumptions (to revisit)

- Crucible is consumable (breaks after process).
- High temperature maintenance is the main skill gate.
- Additives meaningfully influence quality tiers, not just binary success/failure.

## MVP Process Control Clarifications

- If player abandons the process, fuel without active airflow should not reach/hold metal melting temperatures.
- Without operator airflow control (bellows usage), smelting does not truly start and charge remains unmelted.
- This makes operator participation mandatory and prevents passive "ignite and wait" gameplay.

### Anti-AFK Bellows Rule

Problem to solve:
- Holding RMB continuously on bellows (AFK airflow spam) should not be an optimal strategy.

Current design direction (accepted for MVP):
- Sustained unregulated airflow pushes temperature into critical overheat range.
- Overheat uses a two-stage penalty model:
  1. **Stage 1 - Quality degradation**
     - Output quality decreases as overheat time accumulates.
  2. **Stage 2 - Crucible failure**
     - If overheat continues past critical threshold, crucible cracks/bursts and process fails.

Why this model:
- More realistic than a single binary punishment.
- Prevents AFK bellows holding from being optimal.
- Keeps a recoverable mistake window before catastrophic loss.

## Linked Specs

- Gameplay adaptation and system mapping: `docs/GAMEPLAY_ADAPTATION.md`
