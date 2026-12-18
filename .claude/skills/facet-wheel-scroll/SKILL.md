---
name: facet-wheel-scroll
description: "How Facet scrolls: per-frame WheelEvent delivery, Ui.TickWheel polling, HostOptions.WheelSpeed and the /3 InputForUI factor, smooth-scroll Glide (Anim.SmoothScroll, retargeting, StopPropagation, movers win), the cross-mod WheelStamp / Coord slot 9, Skin.WatchWheel TrickleDown, and the trackpad-fraction, ScreenToPanel and virtualised ListView traps. Use before touching wheel, scroll, glide or ScrollView code, or when scrolling misbehaves."
---

# Facet wheel and scrolling (moved from CLAUDE.md)

## Wheel and scrolling

`WheelEvent` delivery differs BETWEEN panels, so the question is per frame, not ever. A single "the
host sends wheel events" flag, set by the first panel to see one, switched polling off for a list
that never got them. `Ui.TickWheel` stands down only on frames where one actually arrived.
**A host can set the wheel's speed** (`HostOptions.WheelSpeed`, panel px per wheel unit, asked on every
scroll), linear on both paths. The polled path moves delta x speed. The panel's own path moves
`delta.y x mouseWheelScrollSize`, and Unity 6's input layer (InputForUI) sends 3 per wheel unit (read
from the 6000.3 IL, 2026-11-12), so the root's trickle-down wheel handler sets each scroller under the
pointer to speed / 3 before it acts. Without a speed it is Facet's own 60, linear too (fractions were
once x400, and a trackpad swipe flew through the page). Unity drops deltas under 0.1 before they become events, so small trackpad fractions scroll only
through the polled path.
**A step glides while `Anim.SmoothScroll` is on** (shared, 0.2; unset reads false: the instant step). It
eases to where the step would have jumped, OutCirc over `Motion.Scale(200)` ms read at the step (0 at speed
0: instant), and a step mid-glide retargets from the offset with a fresh duration, so a settled glide has
moved exactly the step. The first step after a feed covers the frame it arrived in (the glide starts one
`unscaledDeltaTime` back): it runs later that same frame, and from the feed's own instant it moved a sliver,
so a delta every frame (a trackpad) left the glide 17-18 frames behind. One scheduled item per ScrollView
(`Glide`), paused whenever no glide runs, NOT `Anim.Run`: a pooled `ValueAnimation` cannot be stopped safely
once it has finished. The panel's own path glides in the root's trickle-down handler, on the scroller Unity
would have stepped (innermost that can move, `delta.y x mouseWheelScrollSize` against the running glide's
target), and stops the event so the ScrollView's own handler adds no instant step on top (`StopPropagation`;
`PreventDefault` is obsolete in 6000.3). A notch past a glide already heading to that end is the glide's and
is stopped too: Unity would step the live offset there at once, and would not pass the wheel outward while
that view can still move. Each path leaves a notch the other took: the polled one skips a target the event
fed this frame or the last, the event one a target the polled path fed this frame. Movers win: Nav's rebuild
settles a glide at its target before it keeps the offset, its reveal stops the glides it `ScrollTo`s (a row
already in view writes nothing), and anything else is seen as the offset no longer being what the glide read
back after its last write (the setter clamps), which ends the glide and leaves the offset alone.
**The wheel is counted once per frame across mods and versions** (0.2): the first `Input.TickWheel`
with a delta stamps the frame (`Facet.WheelStamp`, an `int[1]` frame number: a float loses frames past
2^24) and the topmost visible window of any version scrolls through its Coord slot 9. A zero delta (a
mod whose read was gated) leaves the frame unspent; a 0.1 window on top has no slot 9 and takes the
frame by doing nothing.
`Skin.WatchWheel` registers with `TrickleDown` because a `ScrollView` that handles the wheel stops
it bubbling. Three causes hid behind "scrolling is broken", all found by logging numbers:

- **A trackpad reports fractions.** The measured delta was `-0.05`; at 40px per unit that moved the
  page two pixels, which looks exactly like nothing.
- **`RuntimePanelUtils.ScreenToPanel` divides by the panel scale and does NOT flip y.** Screen
  `(1606,300)` came back as panel `(1141,213)`, exactly `/1.405`. The flip belongs to the caller.
- **A virtualised `ListView` never grows its content container**, so measuring
  `contentContainer.height` says a 53-row log has nothing to scroll. Ask the list for its item count.
