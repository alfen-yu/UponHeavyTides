# Level 3 – The Coral Reef (`Assets/Scenes/Level2.unity`)

## Overview
Level 3 is the final underwater biome (**The Coral Reef**), featuring a bioluminescent canyon environment, companion allies following the player, story dialogue triggers, player combat controls, and boss AI/physics systems.

---

## 1. Environment & Visual Design (`Level2.unity`)
- **Atmosphere & Lighting:** Exponential squared underwater fog (`(0.02, 0.16, 0.25)`, density `0.015`), directional cyan sunlight, translucent overhead sunbeams (`SunRay_0..4`), and colored point lights (`Light_BackMistTop`, `Light_CenterCanopy`, `Light_CenterBlossom`, `Light_LeftCliff_1/2`, `Light_RightCliff_1/2`, `Light_FloorGlow_*`).
- **Purple Zone (`PurpleZone_ToweringCliffs`):** Multi-tiered rock canyon walls enclosing the left, right, and back perimeter, plus backlit `Mugwort` cliff silhouettes.
- **Red Zone (`RedZone_CliffCorals`):** Dense bioluminescent `Mugwort` (`10.5m–12.8m`, ~75% of cliff height) lining both cliff walls completely, grounded at `Y = 0` with cyan, royal-blue, and violet emission, alongside base coral bushes and sea fans.
- **Brown Zone (`BrownZone_Centerpiece`):** Central canopy coral (`Rafflesia`) topped with a `Mugwort` crown and `Water Lily Flower` blossoms in the middle of the canyon (`(0, 0, 6)`).
- **Yellow Zone (`YellowZone_FloorFlora` & `YellowZone_SeabedFloor`):** Tiled barnacle seabed (`Y = 0`) carpeted with collider-free 3D underwater flora capped at `<= 1.0m` height.

---

## 2. Assets & Libraries Used

| Category | Asset / Library | Files Used | Purpose in Level 3 |
| :--- | :--- | :--- | :--- |
| **3D Flora & Corals** | *Splash of Color - Unique Photogrammetry Plants* (`Assets/Jonathan Foust/Prefabs/`) | `Mugwort`, `Day Aresha Bush_1..4`, `Fish-Hook Kelp_1..3`, `Fish-Hook Kelp Bush_Radial`, `Fish-Hook Kelp Bush_Radial_2`, `Chinese Evergreen`, `Fan Leaf`, `Rafflesia`, `Dogram Plant`, `Water Lily Flower` | Cliff-lining bioluminescent flora, centerpiece canopy/blossoms, and `<= 1m` floor meadow |
| **Canyon Rocks** | *Rocks and Boulders 2* (`Assets/Rocks and Boulders 2/`) | Single-rock prefabs (`Rock1*`–`Rock6*`) | Towering left, right, and back canyon cliffs |
| **Underwater PBR Textures** | *Underwater Assets Textures* (`Assets/UnderwaterAssets/Unity/`) | `Barnacles_BaseMap/Normal`, `AcroporaBlue_BaseMap` + `Acropora_Normal`, `VaseTALL_BaseMap/Normal`, `BranchCoralWide_BaseMap/Normal`, `FeatherBush_BaseMap/Normal`, `TubeCorals_BaseMap/Normal`, `Leafplants_BaseColor/Normal`, `Flower_BaseMap/Normal`, `Flower_Seeds_BaseMap/Normal` | Seabed surface and bioluminescent coral/flora tinting & normal mapping |
| **School of Fish** | *Fish - PolyPack* (`Assets/Alstra Infinite/Fish - PolyPack/Prefabs/`) | `FishV1.prefab` | `SchoolOfFish_Reef` swimming beside the player |
| **Mantis Shrimp Boss** | *Mantis Shrimp* (`Assets/MantisShrimp/source/mantis shrimp.glb` via `com.unity.cloud.gltfast` `6.22.0`) | `mantis shrimp.glb` | `MantisShrimpBoss` at the center plant |
| **Colossal Squid Boss** | *Giant Squid* (`Assets/Resources/giant-squid-rigged.prefab`, `Assets/fbx/squid.fbx`) | `giant-squid-rigged.prefab`, `SquidMaterial.mat` (URP/Lit) | Rigged 84-bone Colossal Squid asset prepared for the final encounter |
| **Combat Animations** | *Universal Animation Library [Standard]* (`Assets/UniversalAnimationLibrary/.../UAL1_Standard.fbx`) | `Armature\|Punch_Jab`, `Armature\|Punch_Cross`, `Armature\|Roll`, `Armature\|Sword_Attack` | Wired into `PlayerAnimatorController` (`Punch`, `PowerStrike`, `Roll`, `Kick`) |
| **Audio & Music** | *Karugamo BGM*, *Aila Scott Free Music Pack*, *Casual Game Sounds U6* | `KBF_3m_Dungeon_Natural_04.ogg`, `KBF_3m_Battle_Boss_02.ogg`, `08-Bittersweet Village Theme.wav`, `DM-CGS-18.wav`, `DM-CGS-21.wav` | Coral Reef music, boss battle music, and combat/rumble SFX |
| **Level 1 Allies** | *Existing Project Assets* (cloned from `Level1.unity`) | `CrabCompanion`, `HermitCrabAlly` (with restored golden shell) | Allies following alongside the player into the reef |

---

## 3. Gameplay, Combat & Scripts Implemented
- **Allies Following (`Assets/Scripts/Level2/AllyFollower.cs`):** `CrabCompanion`, `HermitCrabAlly` (with its golden shell), and `SchoolOfFish_Reef` smoothly flow beside the player using `LateUpdate()` offsets.
- **Story & Flow (`Assets/Scripts/Level2/Level2Controller.cs`):**
  - Entering the glowing flowers (`z > -15.5`) triggers the warning dialogue about the Mantis Shrimp.
  - Reaching the center plant (`BrownZone_Centerpiece`) spawns `MantisShrimpBoss` with a screen-space Boss Health Bar.
  - Defeating the Mantis Shrimp unlocks **Power Strike** on key `[4]`.
- **Player Combat (`Assets/Scripts/Level2/PlayerCombat.cs`):**
  - `[1]` **Punch**: 20 damage (`Armature|Punch_Jab`).
  - `[2]` **Shield (Hold)**: Placeholder shield attached to the player's `LeftHand` bone (`HumanBodyBones.LeftHand`).
  - `[3]` **Dodge & Roll**: `Armature|Roll` forward dash with invulnerability frames.
  - `[4]` **Power Strike**: Unlocked after defeating the Mantis Shrimp (`Armature|Punch_Cross`, 45 damage + star impact `ParticleSystem`).
  - `[5]` **Kick**: 40 damage (`Armature|Sword_Attack`).
- **Glowing Controls HUD (`Assets/Scripts/Interaction/ControlsHUD.cs`):** Pulses with a cyan outline and displays combat controls (`[1]`, `[2]`, `[3]`, `[5]`, and `[4]`) for 35 seconds when the fight begins and when Power Strike unlocks.
- **Mantis Shrimp AI & Physics (`Assets/Scripts/Level2/MantisShrimpBoss.cs`):** Stops at `3.2m` (no continuous player pushback), strafes left/right, telegraphs with an orange-red coil windup, lunges for 34 damage per hit (dodgeable/blockable), and collapses with `Rigidbody` gravity/knockback physics onto the seabed at `0 HP`.
- **Supporting Systems:** `GameState.cs`, `GameAudioManager.cs` (`PlayMusicClip`/`PlaySFXClip`), `DestructibleCoral.cs`, `ColossalSquidBoss.cs`, `Level1Controller.cs` (Level 1 -> Level 2 transition), and `Level2SceneBuilder.cs` (`Tools -> Upon Heavy Tides -> Build Level 2 Coral Reef`).
