# How to make a new pet

Follow the steps in order. Each one ends with something you can check. Do not start with the shader.

The app exists twice: Windows (`windows/`, C# and HLSL) and Mac (`Sources/`, Swift and Metal). They hold the same code with the same names. Make the pet on one side, get it approved, then copy it to the other.

## 0. Pick the kind of pet

| Kind | When | Work | Example |
|---|---|---|---|
| **A. New colours** | the body already exists | one line in `Style.Builtins` | Marmalade |
| **B. New markings on a bird** | same body, other plumage | A + a `breed` number + colours in `plumage()` | jenday next to the conure |
| **C. New four-legged animal** | it walks like a cat, only head, ears or tail differ | new `Animal`, a few bones, a voice | fox, bear |
| **D. New body** | it does not move like a cat (two legs, wings, fins, no legs) | everything in this guide | the birds, `Bird.cs` |

Choose the cheapest kind that is honest. A bird built on the cat's body looked like a cat with spikes, and was thrown away.

**C or D?** Count the legs it walks on. Four legs with the cat's gait is C, also when the animal is lower or rounder: change the pose at the start of `Rig.Build` (lower z above the paws, larger `hipR` and `chestR`) and leave the paws on the ground. Anything else is D.

## 1. Fill in the pet sheet

Copy [`pets/TEMPLATE.md`](pets/TEMPLATE.md) to `pets/<id>.md` and fill in every line. [`pets/jenday.md`](pets/jenday.md) is a finished one. Look at real photos first: at least one from the side, front and back. Ask the person who wants the pet about the three things only they know: the colours that matter to them, the one habit it must have, and its name.

No person to ask, or no photos? Choose for yourself, write "not approved" next to each choice in the sheet, and say so at the end.

Never commit or publish reference photos.

## 2. Know the building blocks

- **A pet is a list of bones** (`Prim`), made again for every picture by `Rig.Build(pose, style, heading, ...)`. A bone is a rounded stick: two end points, a radius at each end, a `Part`, and how softly it melts into the others (`k`: 0 = hard edge, 1 to 2 = joints, 6 to 9 = head and neck into the body).
- **Space**: x = forward, y = left, z = up, the ground is z = 0. The canvas is 240 x 220 units, and the pet stands at (120, 58). A standing pet is 70 to 80 units tall.
- **`H(forward, left, up)`** is a point on the head. It turns with the head and scales with the head slider. Use it for beak, ears, horns and hats.
- **At most 100 bones**, and fewer is faster. A bird has about 40.
- **A move** sets target positions in a `Pose` for one `Act` at time `t`. Springs (`Speed`, `Calm`) do the blending, so never write in-between pictures.
- **Heading**: 0 = facing right, -1.57 = towards the viewer, 1.57 = away. The pet is seen from about 25 degrees above.
- **`Part`** tells the shader what a bone is. The numbers are used in `Rig` and in the shader. Add new ones at the end.

## 3. Register the pet

| What | Windows | Mac |
|---|---|---|
| animal (kinds C, D), **before `picture`** | `enum Animal` in `Style.cs` | `enum Animal` in `Style.swift` |
| the word it says | `Style.Word` and `Words` in `Style.cs` | `Animal.word` and the same list in `Style.swift` |
| built-in style: id, name, colours, sliders | `Style.Builtins` | `Style.builtins` |
| the random "Surprise me" pet | `Style.Surprise` | `Style.surprise` |
| texts: `animal.<id>`, `style.<id>`, `word.<word>` | `Languages/*.json`, all five, both apps use them | |

`Animal` numbers are used in the shader as `u.p3.z` (bird = 5). Inserting one before `picture` keeps the others as they are. `Word` in C# is an array in the same order as the enum.

New `Style` fields must have a default and must survive old saved files: `breed` is 0 when missing.

## 4. Body (kind D, or the odd parts of kind C)

1. Make `windows/<Pet>.cs` with a `partial class Rig` holding `<Pet>Head`, `<Pet>Body` and `<Pet>Tail`. Start from `Bird.cs`.
2. Call them in `Rig.Run` where the bird's are called. Also check the collar's position, `earTop` (where the speech bubble starts) and `paw` (where the tap marks appear) in the same function.
3. Work big to small: torso, head, legs, tail, then face details. Look at it from **eight sides** after each step. The outline alone must tell you which animal it is.
4. Every slider must do something: body, head, ears (the bird's crest), tail, fluff (the bird's tail fan). If the usual label is wrong for this pet, add a text like `edit.crest`.

## 5. Colours and markings

Edit `windows/cat.hlsl` first. `Sources/Renderer.swift` gets the same text.

- **Colour the whole animal, not each bone.** Work out where a point is on the body (hip, chest, neck, head) and choose the colour from that, as `plumage()` does. Colouring by bone gives a visible seam at every joint, and it only shows **in motion**.
- **Let the colours of touching parts blend** where they are almost equally near. Keep the edges of beak, feet and clothes hard.
- **Fade patterns out before a joint.** All six patterns need a sensible answer on this body.
- **Use the style's colours**, not fixed ones, so the editor works. Fixed colours are only for beak, claws and the like.
- **Put clothes slightly in front** (the `worn` part of `shade()`), or feathers poke through.
- Put your code behind a check for your animal. **The other pets must keep exactly the same picture.** Add lines next to the old ones; do not rewrite the old ones.
- **Keep it cheap.** The shader runs for every pixel. `Cells` gives each small square of the picture a list of the bones that can reach it, and `find4` goes through that list once for all four samples. So never loop over all bones in `paint()`, and never call `find()` more often. If the colour of a point depends on a bone that is *hidden* behind another (a crease, a feather edge), add that part to `keep` in `Cells.cs` and `Cells.swift`.

## 6. Moves

Every `Act` needs an answer, and `play` needs one for each toy. A pet with its own body has its own `switch` like `birdMove` and `birdPlay`, switched on by a flag on the `Animator` (`a.bird = s.animal == Animal.bird`). **Whoever draws the pet** must set it: `Still.Live` and `Still.Image` on Windows, `CatView` and `Still` on the Mac, and the tests. Search for `bird =` to find them all. Without it the pet silently moves like a cat.

| Act | When | It should feel like |
|---|---|---|
| idle | standing | breathing, a small look around |
| walk / run | slow / fast mouse | two clearly different ways to move |
| sit, sleep, wake, stretch | left alone | settling, curling up, shaking itself awake |
| leftPaw, rightPaw, bothPaws | left, right, middle click | three different touches, hitting at about 0.1 s |
| drag, roll | hold, scroll | pulled along, tumbling |
| meow | volume | its call, with the mouth in time with the sound |
| purr / fall | gentle / hard shake | happy / dizzy on its back |
| bonk | the pointer goes onto a full-screen program | flat against a wall for 0.16 s, then on its back |
| loading | busy pointer | puzzled |
| play | yarn, mouse, feather, fish | it looks at the toy and really touches it |

- Feet that carry weight stay on the ground (z = 3) and do not slide.
- Use `time` for things that never stop, such as breathing, and `t` for things that begin with the move.
- Give it **one habit of its own** that no other pet has. The birds eat a fry and copy the other pets.
- The head may not move more than 14 units between two pictures at 60 a second. The self-test measures this.

## 7. Voice

1. Add a line in `promo/sound.py`: `voice(length, pitch, mouth shapes, breath)`. Pitch is a list of (moment 0 to 1, Hz). Mouth shapes are (moment, three resonances in Hz).

   | Animal | Pitch | Length |
   |---|---|---|
   | bear | 80 to 135 Hz | 0.9 s |
   | dog | 190 to 430 | 0.2 s, twice |
   | cat | about 425 to 740 | 0.7 s |
   | fox | 520 to 1050 | 0.2 s, twice |
   | bunny | 1150 to 1750 | 0.17 s, twice |
   | bird | 900 to 2100 | 0.28 s, twice |

   Big animals are lower and longer. A real call is mostly its pitch curve, so listen to one and write that down first.
2. Run `python3 promo/sound.py app <empty folder>` (needs numpy) and copy **only** your `voice-<animal>.wav` to `Sounds/`. The name must be exactly that. Both apps find it by themselves.
3. Keep it under a second. `Act.meow` lasts 1.1 s, and the mouth must close when the sound ends.
4. Somebody has to **listen** to it. A model cannot approve a sound.

Only use sounds made here or free to share. The project has no licence file, so do not add recordings.

## 8. Tests to add

In `windows/SelfTest.cs` and `Sources/SelfTest.swift`, next to the bird's:

- every act and toy stays on the canvas, under 100 bones, without jumps
- every shape slider changes the bones
- the style survives saving, and an old file without the new fields still opens
- its own habit happens, and stops when it walks away

## 9. Look at it, moving

Still pictures hide most faults. Go through this list, and look at the picture **yourself** before you show it:

- [ ] eight headings, standing
- [ ] every act, and every toy
- [ ] six patterns, standing and running
- [ ] collar, bow, hat, crown and tiara, standing and running
- [ ] sliders at both ends
- [ ] turning on the spot, and the change from walk to run, in slow motion, looking for seams and flicker
- [ ] at the real size, 72 pixels: can you tell what it is?
- [ ] next to the cat and the fox: same outline, same size, same style?

Then show it to the person who asked for it, as something that **moves**, and wait for their yes. Expect two or three rounds.

## 10. The other side, and the end

1. Copy the pet to the other language. Compare the bones of both by numbers, not by eye.
2. Check that the other pets are the same as before: same bones, same pictures. A difference of 1 or 2 of 255 is rounding. Anything more is **a real change you made**, not a fault of the check: read the lines with a minus in `git diff`.
3. Windows: `--logictest <file>`, `--sheet <picture>` and `--studiotest <folder>` must pass. They need a Windows PC; without one, say they were not run. Set `CATCURSOR_DIR` to a new, empty folder for each, or leftovers from the last run fail the test and your real settings are at risk.
4. Mac: `./build.sh` needs a Mac. If you have none, say so.
5. Add the pet to the README, with a picture.
6. Report what you tested and what you did not.

## Mistakes already made, so you don't have to

| Mistake | What it looked like |
|---|---|
| bird built on the cat's body | a cat with spikes |
| colour chosen per bone | seams at every joint while moving |
| only still pictures checked | the person found the seams, not us |
| pattern running across a joint | stripes that jump when it turns |
| crest left on under a hat | feathers through the hat |
| four copies of a big function in the shader | the pet took 10 seconds to appear |
| editor test on an old settings folder | two failures that were not real |
| one old line lost while adding a new one (`U = ...` in `Rig.Run`) | every pet lost its face; the picture check said so and was not believed |
