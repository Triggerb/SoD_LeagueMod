# Master Yi Asset Plan

## Overview
This document outlines the asset requirements and integration plan for the Master Yi mod in Shape of Dreams.

## 1. Star Icons
We have implemented 20 custom stars (5 per category). Each star needs a unique or thematic icon.

### Destruction (Red)
- **Wuju Speed** (AS): Icon representing swift strikes or wind.
- **Wuju Power** (AD): Icon representing a sword or strength.
- **Wuju Precision** (Crit): Icon representing a target or weak point.
- **Wuju Lethality** (CritDmg): Icon representing a deep cut or blood.
- **Wuju Strength** (AD%): Icon representing a flexed arm or aura.

### Life (Green)
- **Wuju Vitality** (HP): Icon representing a heart or health potion.
- **Wuju Recovery** (Regen): Icon representing a healing aura or leaf.
- **Wuju Resilience** (Armor): Icon representing a shield or scales.
- **Wuju Focus** (Tenacity): Icon representing a meditating monk or mental clarity.
- **Wuju Endurance** (HP%): Icon representing a mountain or stone.

### Imagination (Yellow)
- **Wuju Mind** (AP): Icon representing a glowing brain or eye.
- **Wuju Haste** (Haste): Icon representing a clock or hourglass.
- **Wuju Spirit** (Mana): Icon representing a blue drop or spirit flame.
- **Wuju Clarity** (ManaRegen): Icon representing a waterfall or flow.
- **Wuju Wisdom** (AP%): Icon representing a scroll or book.

### Flexible (Blue)
- **Wuju Agility** (MS%): Icon representing a boot or wing.
- **Wuju Reach** (Range): Icon representing a long sword or extended arm.
- **Wuju Swiftness** (MS Flat): Icon representing a dash or blur.
- **Wuju Flow** (CDR): Icon representing a river or cycle.
- **Wuju Alacrity** (AS%): Icon representing multiple swords.

**Action Item:** Create or source 20 PNG icons (64x64 or 128x128) and place them in `LeagueMod/Assets/Icons/Stars/`.

## 2. Hero Model
Currently, Master Yi uses a placeholder model (likely a capsule or default hero).
We need a 3D model for Master Yi.

**Requirements:**
- Format: FBX or Prefab.
- Rig: Humanoid rig compatible with Unity's Mecanim.
- Materials: Standard or Toon shader materials.

**Action Item:** Import a Master Yi model into `LeagueMod/Assets/Models/MasterYi/`.

## 3. Animations
To bring the hero to life, we need specific animations linked to the `EntityVisual` component.

**Required Animations:**
- **Idle**: Standing still, breathing.
- **Run**: Moving.
- **Attack**: Basic attack animation (sword swing).
- **Q (Alpha Strike)**: Vanish/Teleport animation or rapid strikes.
- **W (Meditate)**: Channelling pose (floating or kneeling).
- **E (Wuju Style)**: Buff activation (sword glow).
- **R (Highlander)**: Run fast / Sprint animation.
- **Death**: Falling down.

**Action Item:** Set up an Animator Controller and link these animations.

## 4. VFX (Visual Effects)
- **Alpha Strike**: Green trail effect, impact flashes.
- **Meditate**: Green healing aura, floating particles.
- **Wuju Style**: Blue/True damage glow on the sword.
- **Highlander**: Trail effect behind the character, speed lines.
- **Double Strike**: Visual cue for the second hit.

**Action Item:** Create or import particle systems for these effects.

## 5. SFX (Sound Effects)
- **Attack**: Sword slash sounds.
- **Alpha Strike**: "Whoosh" sound.
- **Meditate**: Hum/Chant sound.
- **Wuju Style**: Activation sound.
- **Highlander**: Ultimate activation shout/sound.

**Action Item:** Import audio clips and link them to `EntityAbility` or `AttackTrigger`.

## Integration Steps
1.  **Import Assets**: Place files in the `Assets` folder (if using Unity Editor to build bundles) or `LeagueMod/Assets` if loading raw files (requires custom loader).
2.  **Asset Bundle**: The best approach is to build an Asset Bundle containing the Model, Materials, and Animator.
3.  **Code Integration**: Update `MasterYiDefinition.cs` to load the Asset Bundle and instantiate the hero prefab from it instead of creating a primitive.

```csharp
// Example loading code
var bundle = AssetBundle.LoadFromFile(Path.Combine(ModPath, "masteryi.bundle"));
var prefab = bundle.LoadAsset<GameObject>("MasterYi_Skin_Base");
HeroPrefab = UnityEngine.Object.Instantiate(prefab);
```
