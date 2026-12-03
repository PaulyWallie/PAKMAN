# Building your next boss: Boss One as a worked example

This guide describes the implemented giant-slime encounter in **Assets/Scenes/Test.unity**. Work in a duplicate scene when experimenting. Boss1.unity and Boss2.unity were not replaced.

## 1. Understand the responsibilities

**SlimeController** (`Assets/Scripts/Enemy/SlimeController.cs`) owns reusable hop movement, burst launch ownership, temporary collision grace and small-slime separation. Ordinary slimes retain their configured patrol behavior; the giant opts into shared hopping and opts out of small-slime collision reversal.

**BossSlimeController** (`Assets/Scripts/Enemy/BossSlimeController.cs`) is now a SlimeController subclass:
- owns three HP, accepted-hit protection and phase tuning;
- shrinks the resting body and animates a separate visual child;
- spawns 2, 4, then 6 immediately tossed minions and ejects the stomping player;
- raises `Defeated` after the last hurt animation completes.

**BossEncounter** (`Assets/Scripts/Environment/BossEncounter.cs`) is the encounter director:
- detects the player entering the trigger;
- locks controls and changes the camera;
- runs warning particles and the rise sequence;
- starts battle, unlocks the exit on defeat, and resets the attempt on player death.

Keep these responsibilities separate. Changing a boss attack should not require rewriting camera or respawn logic.

## 2. Study the hierarchy in Test

```
Boss Slime                          (scene root, starts inactive)
  Visual                            (sprite only)

BossTrigger                         (active BoxCollider2D trigger + BossEncounter)
  LeftPoint                         (static arena boundary)
  RightPoint                        (static arena boundary)
  Surface Point                     (boss foot position when emerged)
  Buried Point                      (boss foot position below the ground)
  Boss Framing Anchor               (center of expected visible boss bounds)
  Boss Entrance Target Group
  Boss Entrance Camera              (starts inactive)
  Emergence Dust
```

Keep the encounter director active even while the boss is hidden. Otherwise its trigger, reset subscriptions and cutscene coroutine cannot run.

LeftPoint/RightPoint belong to the active BossTrigger, not the moving boss. Surface/Buried anchors are not children of the moving boss either. BossEncounter activates the boss object directly; no holder reference is needed.

## 3. Build the physics body before the visuals

On Boss Slime:
- Rigidbody2D: Dynamic, Freeze Rotation Z, Continuous collision, Interpolate.
- CircleCollider2D: local radius 0.3, local offset (0, 0.3).
- Health: Max Health **3**.
- BossSlimeController: attach only one enemy controller.
- AudioSource: Play On Awake off; assigned to the boss's Cry Source.
- Layer **10**, matching the player's Enemy Layer mask (1024).

The existing giant uses root scale (3,3,1). Its root is treated as the foot anchor. Its Visual child is positioned locally at (0,0.3125,0), matching this sprite's pivot and height. These values are specific to this sprite: fit the collider and foot anchor again for a different creature.

Why a separate Visual child? Squashing the entire physics root would distort collisions while the player is trying to stomp. Here the child does the temporary rubber-band motion; the root changes size only as the boss permanently shrinks between phases.

The unused disabled Animator was removed from the Test boss. Its authored animation assets were kept. The script owns rise position and elastic shrinking/stretching, so no Animator should overwrite those transforms. Ordinary slime animation is unaffected.

Do not keep duplicate Health, PlayerHealthController or enemy controllers. Do not use almost-zero-height trigger colliders as a damage system accidentally.

## 4. Fill the BossSlimeController Inspector

| Field | Test setup | What it controls |
|---|---|---|
| Visual | Visual child's SpriteRenderer | The temporarily deformed sprite |
| Left Point / Right Point | BossTrigger's static arena anchors | Horizontal limits |
| Ground Layer | Ground, layer 6 / mask 64 | Grounded hop detection |
| Hop Force | 6 | Upward launch velocity |
| Hop Interval | 1.1 seconds | Grounded delay; shorter in later phases |
| Phase Speeds | 2, 3, 4 | Speed after 0, 1, 2 accepted hits |
| Phase Sizes | 1, 0.8, 0.65 | Resting size multipliers |
| Hurt Duration | 0.75 seconds | Both elastic-animation time and damage lockout |
| Minion Prefab | Slime component on Assets/Prefabs/Enemies/Slime.prefab | Spawned ordinary enemies |
| Spawn Grace | 0.35 seconds | Protected flight interval before AI resumes; bodies move immediately |
| Player Launch Velocity | (5, 10) | Horizontal-away and upward successful-stomp launch |
| Minion Launch Velocity | (3.5, 5) | Outward/upward burst, with slight vertical spread |
| Cry Source | Boss AudioSource | Hurt feedback source |
| Hurt Cry | Existing Hit_Hurt2.wav | Replaceable placeholder cry |

Use nonempty speed/size arrays and positive durations. Tune one variable at a time.

Minions receive ChasePlayer behavior and the boss's enemy layer on their spawned instances. Their shared source prefab is not changed into a boss.

### Hit flow to copy

```
TakeDamage(1)
  reject unless Fighting
  enter Hurt immediately
  increment hit index once
  apply one HP damage
  spawn hitIndex * 2 minions
  play cry and elastic motion
  wait until elastic motion finishes
  return to Fighting OR raise Defeated and hide the boss
```

Set the Hurt state **before** calling Health.TakeDamage. Health raises events synchronously; multiple collisions in the same frame must not count as extra hits.

EnemyController.ResolveStomp now owns the complete stomp response. Ordinary enemies still apply one damage and Bounce. The boss override applies one accepted hit and calls PlayerController.Launch; rejected hits use the normal bounce without another burst. Do not separately call Bounce after ResolveStomp, because it would overwrite the boss's intended launch.

On the killing hit, `Die()` does not immediately hide the body. The override marks death, allowing the final burst and hurt animation to finish first. The final six enemies remain alive after victory.

## 5. Make the ground emergence trigger

BossTrigger has a trigger BoxCollider2D and BossEncounter. In Test its size is (2,6), offset (0,-1), so a ground-level player can enter it.

Place Surface Point at the actual ground top where the boss's feet should finish. Test ground is y=-1. Buried Point is y=-4. Do not guess the height from the sprite center: use the collider's bottom edge.

Assign all BossEncounter references:
- Boss -> BossSlimeController (inactive scene-root object);
- Player -> existing PlayerController;
- Level Manager -> current scene manager;
- Surface Point / Buried Point;
- Ground Particles -> Emergence Dust;
- Intro Camera -> Boss Entrance Camera;
- Brain -> Main Camera's CinemachineBrain.

Test timing: warning 0.5s, rise 1.25s, settle 0.25s, camera blend 0.35s.

The trigger starts only once per attempt. `ResetEncounter()` rearms it.

## 6. Build the particles without new artwork

Emergence Dust uses a ParticleSystem at Surface Point:
- Play On Awake off;
- brown/tan small particles;
- box emitter approximately 3 units wide;
- emission around 80 particles/second;
- lifetime 0.5–1s, speed 1.5–3;
- Sprites/Default material saved as Assets/Materials/BossDust.mat;
- sorting just above the boss sprite.

Play during warning/rise; stop emitting at handoff. On reset use StopEmittingAndClear, not just Stop, so old particles do not survive the next attempt.

## 7. Build the Cinemachine entrance shot

The installed package is Cinemachine **6.6.0**. Use its actual API/Inspector rather than old Cinemachine 2 tutorials.

Boss Entrance Camera contains:
- CinemachineCamera, orthographic, higher priority (20);
- CinemachinePositionComposer, camera distance 10;
- CinemachineGroupFraming, framing size 0.75, orthographic range 5–12;
- Follow -> Boss Entrance Target Group;
- LookAt -> none, preserving fixed 2D rotation.

Target group members:
- player, weight 1 / radius 1.2;
- Boss Framing Anchor, weight 1 / radius 2.

The framing anchor is at the expected emerged boss center, not its buried foot position. This anticipates the appearance rather than chasing an underground body. Adjust its radius when using a larger sprite.

Keep the main camera's CinemachineBrain and the normal gameplay camera. During the entrance, the normal gameplay camera retains its existing LevelBounds confiner. After handoff, BossEncounter swaps that confiner to the Boss Camera Bounds polygon for the battle. Defeat, reset or disabling the encounter restores the previous bounding shape/enabled state. The intro camera remains separate and is not constrained by the battle polygon.

BossEncounter temporarily uses a short Brain blend, activates the intro camera, then deactivates it and waits for handoff before starting combat. It restores the previous blend afterward.

## 8. Preserve movement, combat and pause state

PlayerController.SetEncounterLocked is separate from stopInput. This lets pause/game-over retain their own lock instead of the boss cutscene accidentally turning input back on.

The encounter lock clears jump/coyote buffers and horizontal velocity. Movement, jumping and stomping honor it. PlayerHealthController rejects damage during that lock; enemy contact damage/knockback honors it too.

Do not disable the PlayerController or the entire player during a cutscene. The camera, animation, health and input dependencies still need a valid player object.

## 9. Connect victory and restart

On this scene's LevelManager, enable **Require Boss**. Leave it disabled on normal levels.

The existing LevelSkull requirement still applies independently:

```
CanEndLevel = skull requirement satisfied AND boss requirement satisfied
```

BossEncounter calls SetBossDefeated(true) when lethal feedback finishes. It does not load the next scene automatically. Surviving minions, including the last six, can be fought or escaped through the exit.

LevelManager.PlayerDied fires once for an accepted death, before delayed respawn or last-life game over. BossEncounter subscribes to it and:
- cancels its cutscene;
- restores only owned control/camera changes;
- clears dust;
- removes only this boss's spawned enemies;
- restores 3 HP, initial scale and initial phase speed;
- buries/hides the boss;
- relocks the boss gate and rearms the trigger.

The same reset policy applies if the player dies after boss defeat but before leaving. Persistent upgrades and carried lives are not erased.

## 10. Try it yourself for the next boss

### Next boss uses the same slime mechanics
1. Duplicate the boss root and BossTrigger setup into a copy of the next boss scene.
2. Keep only one intended active encounter for that scene's single boss gate.
3. Reassign scene-specific player, manager, Brain, anchors and limits.
4. Swap Visual sprite and fit the collider/foot anchor.
5. Tune size, hop force, speeds, intervals, hurt duration and particle colors.
6. Choose an actual hurt-cry clip and wire audio routing.
7. Reframe the two-target camera for the new arena and boss size.
8. Enable Require Boss and test the complete reset/exit flow before adding more attacks.

### Next boss has completely different attacks
Create an EnemyController subclass rather than copying the entire player controller. Keep the state concepts and lifecycle methods, but replace the movement/attack logic.

**Important limitation:** BossEncounter currently has a BossSlimeController reference. It is a working slime-encounter director, not a general-purpose boss framework. For a different boss class, adapt that reference and the calls/events (`PrepareIntroduction`, `BeginBattle`, `ResetBoss`, `Defeated`) to your new class. When a second distinct boss actually exists, that repeated contract is a reasonable point to introduce a shared BossController base or interface—not before.

Keep waiting/intro/hurt/dead damage guards and one-owner reset logic. Avoid changing EnemyController defaults in ways that break ordinary enemies.

## 11. Your test checklist

- Enter trigger twice: only one entrance starts.
- Attempt movement/jump during intro: player stays locked.
- Pause during intro: it resumes without a stranded lock.
- Check both subjects fit the camera at your intended resolutions.
- First real stomp: HP 3→2, two minions, elastic response.
- Repeat damage during hurt: no new wave or HP loss.
- Second hit: four more minions, smaller/faster boss.
- Third hit: six more minions, boss defeated, exit allowed once skulls are also complete.
- Touch boss from side during battle: normal player damage and knockback.
- Die during intro, hurt and after victory: clean restart, no old minions.
- Reach zero lives: game over still locks the player.
- Reload scene: no missing references or duplicated health components.

## What was verified automatically for Boss One

Passed in Play Mode: actual trigger entry, two-subject entrance framing in current Game view, intro movement lock and damage rejection, actual player stomp, real boss hopping, three HP, ignored repeat damage, 0.8 size / 3-speed phase, 4-speed final surviving phase, 2/4/6 bursts, retained final minions, combined exit gate and accepted-player-death reset. An entrance screenshot was inspected visually. Temporary tests were removed and the saved lives value restored.

Not exhaustively tested: every alternate resolution, full extended fight difficulty, audible quality of the placeholder cry, pause mid-intro, physical side-contact damage and every last-life/cancellation timing. Test these manually while tuning. A bespoke shriek audio asset has not been generated.

## 12. Launch and collision separation: why velocity ownership matters

A Rigidbody2D velocity assignment is not enough if normal movement writes a different velocity on the next frame. This previously happened in both the player's HandleMovement and the minion's chase AI.

- PlayerController.Launch maintains its horizontal launch for a short interval while gravity continues. It does not call TakeDamage, trigger player hurt animation or grant unrelated invulnerability. Real damage knockback, encounter locks and pause/game-over input locks take priority. On disable/respawn the launch state is cleared.
- SlimeController.Launch does the same for minions. Their bodies are simulated immediately, and their outward/upward flight is visible rather than waiting in midair. They briefly ignore the source boss and player collider; those exceptions are restored automatically, or on disable/reset. Existing ignore settings are not undone.
- Spawn placement starts near the boss body. Terrain adjustment has a bounded search and an overhead fallback, not an unlimited while loop.
- Small-slime side contacts produce opposite horizontal motion for 0.4 seconds with a 0.65-second separation cooldown. Vertical contacts and the giant boss are excluded. Their normal patrol/chase behavior resumes afterward. Y velocity is preserved.
- The giant reuses SlimeController's hop movement through protected overrides. Its CanMove override stops that motor during Waiting, Intro, Hurt and Defeated. Its collision-response override excludes it from small-slime separation.

Small Slime Separation fields live on SlimeController: Separation Duration (0.4), Separation Cooldown (0.65), Separation Speed (2.5). These also appear through inheritance on the boss but do not apply to its explicitly disabled small-slime reaction.

### Refinement verification
Passed in Play Mode: actual stomp gives player outward/upward motion without health loss, player and minion launch X velocity survives subsequent physics frames, minions are simulated immediately, stretch is active during hurt, permanent shrinking completes, 2/4/6 waves and final minions remain, two colliding small slimes separate over multiple frames, player death resets/clears the boss, re-entry starts intro, and mid-intro cancellation clears the lock and hides the boss. A runtime burst screenshot was inspected; the assigned cry source/clip were checked, not judged audibly.

Removed one redundant Boss Holder object and one unused disabled Animator from Test. Removed duplicate boss hop code, the unused HitAccepted event and one delayed release coroutine per spawned minion. Shared slime behavior now owns cached body references and collision-grace cleanup. These are verified structural/work reductions, not a measured FPS improvement. No pooling framework, new packages or global collision-matrix changes were introduced.
