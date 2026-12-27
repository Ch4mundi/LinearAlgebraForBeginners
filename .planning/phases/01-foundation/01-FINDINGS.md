# Findings: can C# in the browser handle whole photos, and how does a plane move truthfully?

Measured on 2026-12-27 in throwaway projects: Apple M5, headless Chrome 159, SDK 10.0.405, Blazor WebAssembly published without AOT compilation. "Slowed down" means Chrome's processor throttling by 4. No phone and no Windows computer has been measured. Reading a photo from the canvas and writing it back is not included.

## Photos

| Work | Time | Slowed down |
|---|---|---|
| Straighten, preview of 480 x 360, smooth between pixels | 10 ms (first time 31) | 32 ms (46) |
| Straighten, 1200 x 900 | 51 ms | 204 ms |
| Straighten, 1600 x 1200 | 91 ms | 364 ms |
| 3 x 3 colour matrix, 1600 x 1200 | 84 ms | 345 ms |
| Eight equations for four corners | 0.007 ms | 0.03 ms |

- **C# is fast enough for everything in the lab.** While a corner is dragged, straighten a preview; when it is released, the whole photo
- Larger photos take longer in proportion: 12 million pixels would need about 0.6 s, slowed down 2.3 s. So they need portions, and 05-DESIGN.md has to set a limit for the size. Memory was not measured

## Layers (SVD)

One matrix, sides as given. "Three colours" means red, green and blue side by side in one wide matrix.

| Picture | One colour | Three colours | Three colours, slowed down |
|---|---|---|---|
| 256 x 341 | 0.14 s | 0.26 s | 1.1 s |
| 384 x 512 | 0.47 s | 0.83 s | 3.5 s |
| 512 x 682 | 1.1 s | 1.9 s | 8.1 s |

- **Method:** multiply the matrix by its own transpose on the short side, find the eigenvectors of the result (Householder steps, then QL), and get the other side from them. With `Vector<double>` it is about a third faster. The rebuilt picture was at most 2e-12 off
- One-sided Jacobi is simpler to read but five times slower (256 x 341, one colour: 0.74 s)
- Weakness: singular values below about a hundred millionth of the largest are lost. This does not matter for pictures. It has to be said in the code, and small matrices in chapter 12 need their own exact way
- Adding one layer to a picture of 384 x 512 in three colours: 1.5 ms, slowed down 6 ms. So a slider for the number of layers can follow the finger
- Use pictures of about 384 x 512 for layers, whatever the size of the photo

### What layers are good for

Eight photos, 512 x 512, saved with the tools of macOS. "Numbers" is the share of the numbers that have to be kept.

| | Numbers | Quality, eight photos |
|---|---|---|
| 5 layers | 1 % | 18 to 31 dB |
| 20 layers | 5 % | 21 to 40 dB |
| 40 layers | 10 % | 24 to 46 dB |
| 80 layers | 21 % | 29 to 52 dB |

- Three colours side by side need fewer numbers than each colour alone (10 % instead of 16 % for 40 layers) at nearly the same quality (0.3 to 1.8 dB less)
- **The saved file does not get reliably smaller.** As PNG, the picture of 40 layers was larger than the original in 2 of 8 cases, equal in 1, and at most about 10 % smaller in the other 5
- **JPEG is far better:** 23 to 106 KB for the same photos (quality 80), out of 768 KB
- So chapters 12 and 13 say: layers show how little a picture needs and what belongs together in it. Nobody should promise a smaller file

## The way from the resting plane to the moved one

An animation that moves every number of the matrix straight to its goal is wrong for turns: halfway through a half turn, the whole plane is squashed into one point.

| | Halfway through a half turn | Halfway through a slant |
|---|---|---|
| **Straight way:** every number moves evenly | everything in one point | slanted by half, as expected |
| **Turning way:** see below | a quarter turn, as expected | slightly turned and stretched |

**Turning way** for the matrix with the rows (a, b) and (c, d), and a share t from 0 to 1:
1. Angle: `atan2(c - b, a + d)`. Turn the matrix back by it. What is left is symmetric: S
2. The plane at t is: first the straight way from the resting plane to S, then a turn by t times the angle

Tested with 20,000 matrices with entries from -3 to 3 in steps of 0.5: without a flip (determinant above 0) the plane is never flattened on the way. With a flip it is flattened exactly once, and that is the truth: a plane cannot be mirrored without leaving it.

## When is a determinant 0?

With tenths, which a visitor can set by dragging, 1,440 of 17,441 determinants that are exactly 0 come out as something else in doubles, at most 4.4e-16 (example: -2, -1.6, -1.5, -1.2). The smallest real one is 0.01. So "flat" needs a tolerance, in one place in the library. Never compare with 0 elsewhere.

## Consequences

1. No WebGL and no AOT compilation: neither is needed
2. `Matrix2D` offers both ways, and the experiment chooses: turning for turns and for free matrices, straight for slants
3. SVD is built in 04-04, when chapter 12 needs it. Its risk is known now
