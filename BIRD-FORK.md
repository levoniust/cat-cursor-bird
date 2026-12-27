# Fork: the birds

Fork of [brocketdesign/cat-cursor](https://github.com/brocketdesign/cat-cursor) by Tim (levoniust/cat-cursor-bird), adding two birds: a jenday conure (*Aratinga jandaya*), the main one, and a pineapple-type green-cheeked conure, matched to photos of a real one.

## How the bird is built

The other animals share one four-legged body. The bird has its own, in `windows/Bird.cs` and `Sources/Bird.swift` (the same code twice):

- **Body** (`BirdHead`, `BirdBody`, `BirdTail` / `BirdRig`): hooked beak in two halves that opens, small crest that stands up when it calls, two legs with toes, wings of an arm and five feathers that fold or fan, a long tail.
- **Moves** (`birdMove`, `birdPlay`): every `Act` and every toy. Two extra pose values, `wing` (0 folded, 1 open) and `flap` (-1 down, 1 up). `Animator.bird` switches them on; whoever draws the character sets it from the style.
- **Plumage** (`plumage()` in `windows/cat.hlsl` and in `Sources/Renderer.swift`, the same text): main colour = back and wings, second colour = chest (jenday: head), "inside of ears" colour = cheeks (jenday: also the belly). Colours and patterns are laid out over the whole bird (hip to neck to head), not bone by bone, and `shade()` blends the parts that are almost equally near. That is what keeps seams away while it moves. Patterns fade out before a joint. Clothes and beak are drawn slightly in front, so feathers do not poke through.
- **Which bird** (`Style.breed`): 0 or missing = green-cheeked conure, 1 = jenday. Same body and moves, other markings, beak and feet. A third bird needs a number, its colours in `plumage()`, a built-in style and an entry in `Breeds`.

| What you do | What it does |
|---|---|
| move / move fast | waddles with a head nod / flies |
| click, right, middle | pecks, reaches out a foot, jumps on it |
| drag, scroll | pulls with its beak, tumbles |
| volume | squawks with its wings up |
| shake gently / hard | dances / spins and lands on its back |
| nothing | perches, eats a fry from its foot, stretches its wings, plays, sleeps in a ball |

## Only the bird

- **It copies the others.** Every third call is another pet's word in that pet's voice: cat, dog, fox, bunny, bear, then round again (`Animator.echo`). Give it a word of its own in the editor and it keeps to that.
- **It eats a fry.** After two seconds of sitting it holds one in its foot and nibbles it down (`Pose.snack`).

## In the editor

"Which bird" switches between the two and brings that bird's colours along. A character turned into a bird starts as the jenday.

Every setting works on the bird. "Ears" is its crest, "Inside of ears" its cheeks and "Tail fluff" how far the tail fans out, and they are labelled so in all five languages. The second colour is always there, because it is the chest. Patterns are drawn on the feathers, never on beak, feet or eyes.

## Lighter drawing

- `Cells` divides the picture into small squares and lists the bones that can reach each one. The shader looks only at those, and works out the four samples of an edge pixel together. Only the part of the canvas with the pet in it is drawn.
- **Save power** (Cursor tab, off by default) draws fewer pictures per second; every picture stays the same.
- Measured on Windows with an RTX 5070 Ti, graphics time per picture at 900 pictures a second: jenday flying 0.14 to 0.09 ms, black cat running 0.10 to 0.05 ms.
- A release build carries its compiled shader, so the pet appears at once.

## The reptiles, the crown and the tiara (Windows only for now)

- `windows/Lizard.cs` (Beardie) and `windows/Snake.cs` (Cleo and the corn snake), with their skin in `scales()` in `windows/cat.hlsl`. `Animator.kind` picks the moves. Their pages are in [`docs/pets`](docs/pets).
- `Rig.Crown` and `Rig.Tiara`. Ears move aside for a crown, and crests and spikes on the head make room.
- Checked on 2026-12-26: all 183 `--logictest`, `--sheet` and editor checks pass on Windows 11, and the characters that were there before look the same without a crown. The Mac app does not have any of this yet.

To make another pet, follow [`docs/NEW-PET.md`](docs/NEW-PET.md).

## Checked on 2026-12-26

- Windows: built on Windows 11, `--logictest` all checks pass, `--sheet` drawn with Direct3D, the editor test passes with the jenday selected.
- Mac: not built (needs a Mac). The Swift moves and bones were compiled on Linux and give the same numbers as the C# in 1,920 frames for the two birds; the shader text is generated from the HLSL. That text was also run on Linux through a small C++ stand-in for Metal: in 714 frames of 13 characters it differs from the version before the lighter drawing by at most 2 of 255. The Mac app itself, its new switch included, has never been started.
- The other animals: same bones as upstream in 7,680 frames, and 11 of them drawn in 6 poses each give the same picture as before.

No LICENSE file exists upstream, so this fork has none either.
