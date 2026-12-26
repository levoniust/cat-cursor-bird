# Fork: the conure

Fork of [brocketdesign/cat-cursor](https://github.com/brocketdesign/cat-cursor) by Tim (levoniust/cat-cursor-bird), adding a bird: a pineapple-type green-cheeked conure, matched to photos of a real one.

## How the bird is built

The other animals share one four-legged body. The bird has its own, in `windows/Bird.cs` and `Sources/Bird.swift` (the same code twice):

- **Body** (`BirdHead`, `BirdBody`, `BirdTail` / `BirdRig`): hooked beak in two halves that opens, small crest that stands up when it calls, two legs with toes, wings of an arm and five feathers that fold or fan, a long tail.
- **Moves** (`birdMove`, `birdPlay`): every `Act` and every toy. Two extra pose values, `wing` (0 folded, 1 open) and `flap` (-1 down, 1 up). `Animator.bird` switches them on; whoever draws the character sets it from the style.
- **Plumage** (`plumage()` in `windows/cat.hlsl` and in `Sources/Renderer.swift`): main colour = back and wings, second colour = yellow chest, "inside of ears" colour = cheeks; the orange of the head is mixed from the second colour.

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

Every setting works on the bird. "Ears" is its crest, "Inside of ears" its cheeks and "Tail fluff" how far the tail fans out, and they are labelled so in all five languages. The second colour is always there, because it is the chest. Patterns are drawn on the feathers, never on beak, feet or eyes.

## Checked on 2026-12-26

- Windows: built on Windows 11, `--logictest` all 102 checks pass, `--sheet` drawn with Direct3D.
- Mac: not built (needs a Mac). The Swift moves and bones were compiled on Linux and give the same numbers as the C# in 960 frames; the shader text was compared with the HLSL.
- The other animals: same bones as upstream in 7,680 frames.  The 12 other pets were also drawn with the shader before and after the rework (8 poses each): identical pixels.

No LICENSE file exists upstream, so this fork has none either.
