# PetRoam: future pet profiles

This is a design contract for future contributors, not a claim that custom
profiles or other species can already be loaded. The current release ships
only Nero and Balder, both cats, with their existing independent behavior.

## Separate the pet from the species

A future profile should keep a stable ID, display name, species ID, artwork
manifest, physical size and personality distinct. Names and portraits belong
to individual pets. Available movements, care behavior and compatible social
interactions belong to the species and its supplied animation set.

Cats can walk, loaf, groom their own head/face with a paw, lick their body,
recline, sleep, chase and mutually groom. A future dog or rabbit must provide
its own appropriate animation set; it should not inherit feline grooming,
loafing or gait merely because the desktop renderer is shared.

## Personality and changing needs

Future data-driven profiles can describe activity, sociability, curiosity,
grooming preference, play style and preferred resting locations. Keep energy
and mood as changing runtime state rather than fixed personality. Each pet
must retain its own schedule, animation clock, reactions and random choices.
Social interaction requires awake, nearby, receptive pets and a compatible
species/animation pairing. Do not interrupt naps or make every pet join play.

## Artwork capabilities

The future manifest should map named actions to frame rectangles, durations,
anchors and visible size measurements rather than requiring every species to
use today's cat atlas rows. Unsupported actions should fall back to a valid
idle or rest action, not substitute another species' motion. Keep shared
interaction scenes explicit, identifying both participants.

## Scope and later customization

For now, only Nero and Balder are included. Other cats, other species, a profile
editor and optional website-generated download packages are later work.
Open-source users may already fork the MIT-licensed project with their own AI
service. A possible paid website would charge for preparation and packaging,
not remove the free app. Measure generation usage, retries, build/storage and
payment costs before setting that service's margin. Private reference photos
and videos must stay outside public source packages.

## Rename compatibility

PetRoam retains the legacy Windows settings directory and single-instance
mutex, and Linux config/lock paths, so previous user preferences keep working
and old/new app instances cannot run on top of each other. The Windows
installer retains its AppId. The Debian `petroam` package replaces
`nero-og-balder`; its desktop entry and command use the new name.
