# Planned body language

This is the next development step, not a feature of v0.1.10. The current release
adds directional seated head turns, attention to a fly, and brief greetings.
It does not yet coordinate the tail, ears and whole-body stance as one system.

Use a shared attention/body-language state to coordinate head direction, ears,
tail, posture and movement, while retaining each pet's independent timing.
The owner specifically requested that the tail be part of this work.

Planned visual states:

- Relaxed: soft posture, calm gaze and occasional small tail movement.
- Attentive: gaze and ears orient toward the same target; subtle tail-tip motion.
- Hunting/play: lowered or poised body, focused head and ears, controlled tail
  twitching, then a short pounce and recovery.
- Friendly encounter: a brief look/sniff or play invitation, followed by return
  to each pet's own activity. Encounters do not happen on every contact.
- Grooming: paw licking before head washing, with independent body-grooming phases.
- Sleeping: protected from attention events; any motion remains very subtle.

New tail/ear artwork must match each cat, preserve complete bounds and anchors,
and work with the head turns. Do not substitute constant wagging for cat body
language or infer one emotion from a single cue. Keep transitions gradual and
ensure the same behavior is available on Windows and Linux.
