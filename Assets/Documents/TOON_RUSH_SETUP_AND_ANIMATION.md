# Toon Rush — Setup & animation (simple version)

**You handle:** prefab, Animator Controller (states + transitions), UI, scenes.  
**Scripts handle:** movement, smooth steering, and Animator parameter values.

No blend trees required. No Cinemachine — `PlayerFollowCamera` is a small custom follower.

---

## Controls

| Input | Action |
|--------|--------|
| **W / Up** | Accelerate forward along facing |
| **S / Down** | Accelerate backward (slower cap — `Max Reverse Speed`) |
| **A / Left** or **D / Right** | **Hold** to steer yaw **smoothly** (degrees per second). **Faster** while **W** is held (running arc / slight diagonal), **slower** when only A/D (turn in place). No snap steps. |
| **Space** | Jump only while **moving enough** (see `Min Forward Speed To Jump` on `PlayerController`). Short **coyote** if you run off a ledge with speed. |
| **Left Ctrl** or **Right Ctrl** + **W** | Slide (grounded, moving forward) |

**Inspector:** `Steer While Running…`, `Steer While Idle…`, `Steer Only When Grounded`. Jump: **`Min Forward Speed To Jump`** (default **1.2** — raise to require a faster run; lower if you struggle to jump). **`PlayerAnimator`** clears the **`Jump` trigger** when you **land** so the jump state can exit cleanly.

**`Speed` (Animator):** driven from **max( horizontal Rigidbody speed, intended along-facing speed )** so it does not stay at 0 while you are still accelerating or if velocity reads low.

---

## Animator — use **Speed** for run vs idle

Create a **float** parameter named **`Speed`** (or rename the string on `PlayerAnimator`).

- **`Speed`** is **0..1**: built from **horizontal** `Rigidbody` velocity vs your max forward/reverse speeds.  
- Example transitions: **Idle → Run** when `Speed` **Greater** `0.1` and `IsGrounded`; **Run → Idle** when `Speed` **Less** `0.1`.

Combine with **`IsGrounded`** if you do not want a “run in air” look (e.g. only run when `Speed > 0.1 && IsGrounded`).

| Parameter | Type | Notes |
|-----------|------|--------|
| **Speed** | Float | 0 idle, ramps toward 1 when actually moving on XZ |
| **IsGrounded** | Bool | Physics ground check |
| **Slide** | Bool | True whole slide |
| **Jump** | Trigger | Once per grounded jump |

When **`InputEnabled`** is false, **`Speed`** is forced to **0** and **Slide** off.

---

## Character root

1. **Rigidbody** — freeze rotation **X** and **Z** only (yaw from script).  
2. **CapsuleCollider** + **`PlayerController`** ground **Layer** mask.  
3. **Animator** + **`PlayerAnimator`**.  
4. Root motion **off**.

---

## Camera

`PlayerFollowCamera` — **`Local Offset`** in player space (default behind + above); rotates with the character.

---

## Prototype menu

**Toon Rush → Setup → Create Prototype Race Scene** — test track; swap in your character prefab when ready.

---

## Checklist

- [ ] Float **`Speed`** + bools/trigger as above (or renamed fields on `PlayerAnimator`).  
- [ ] Transitions use thresholds like **`Speed > 0.1`**.  
- [ ] Ground layer + Rigidbody Y rotation allowed.

---

## Troubleshooting (jump / IsGrounded / jitter)

**`IsGrounded` never true, cannot jump**

1. On **`PlayerController`**, set **Ground Layer** to the **same layer(s)** as your floor (e.g. only **Ground**). If it is **Nothing**, the script falls back to layer **0 (Default)** and logs a warning — your floor must be on **Default** in that case, or assign the mask properly.  
2. The floor must have a **non-trigger** collider (ground checks ignore triggers).  
3. The character needs a **CapsuleCollider**; probes start from the **bottom** of its bounds.

**Animator parameters look dead**

- Parameter names on **`PlayerAnimator`** must match the Animator Controller **exactly** (case-sensitive), including **`Speed`**, **`IsGrounded`**, **`Slide`**, **`Jump`**.

**Camera jitter**

- The player **`Rigidbody`** uses **Interpolation** (set in code). If you still see jitter, raise **`Position Damping`** / **`Rotation Damping`** on **`PlayerFollowCamera`** slightly (defaults are tuned for 60 FPS).
