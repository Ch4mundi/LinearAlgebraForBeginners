# Roadmap: Linear Algebra for Beginners

## Overview

First a tested C# library, the bilingual app taken over from the Fractals project, and the plane that a matrix can move, because nearly every experiment uses it. Then the chapters: arrows, matrices as movements, and four chapters that go further, to eigenvectors, space, the best line and SVD. Each chapter leaves something that the Picture Lab needs. The lab then puts it together for the visitor's own photo. The last phase polishes, ships and adds the menu entry.

## Phases

- [x] **Phase 1: Foundation** - C# library, bilingual shell under `/LinearAlgebra`, the plane that a matrix moves, the matrix box, publish script
- [x] **Phase 2: Arrows** - Three chapters: arrows, mixing, shadows
- [x] **Phase 3: Matrices** - Five chapters: moving the plane, one move after the other, area, the way back, equations
- [ ] **Phase 4: Further** - Four chapters: eigenvectors, space, the best line, layers (SVD)
- [ ] **Phase 5: Picture Lab** - Own photo: straighten, turn, recolour, take apart, save
- [ ] **Phase 6: Polish and Ship** - Phones, accessibility, release, "Full Stack" menu entry

## The chapters

| # | Address | English | German | The visitor | Leaves for the lab |
|---|---|---|---|---|---|
| 1 | `arrows` | Arrows | Pfeile | walks along arrows, adds and stretches them, and learns that they are called vectors | |
| 2 | `mixing` | Mixing two arrows | Zwei Pfeile mischen | reaches every place with two arrows, and finds out when that fails | |
| 3 | `shadows` | Shadows | Schatten | drops the shadow of one arrow on another, and gets lengths and right angles from it | |
| 4 | `moving` | Moving the whole plane | Die ganze Ebene bewegen | drags two arrows, and the whole plane follows: that is a matrix | turning, mirroring, slanting a picture |
| 5 | `in-a-row` | One move after the other | Eine Bewegung nach der anderen | multiplies matrices as movements, and sees that the order matters | several changes as one |
| 6 | `area` | How much area? | Wie viel Fläche? | watches areas grow, flip and vanish: the determinant | when four corners are no sheet |
| 7 | `way-back` | The way back | Der Weg zurück | undoes a movement, and finds the ones that cannot be undone | asking for every new pixel where it came from |
| 8 | `equations` | Two equations, one place | Zwei Gleichungen, ein Ort | solves equations as crossing lines and as mixing, then step by step for more unknowns | eight equations for four corners |
| 9 | `own-directions` | Arrows that keep their direction | Pfeile, die ihre Richtung behalten | hunts for the arrows a matrix only stretches: eigenvectors | |
| 10 | `space` | Into space | In den Raum | turns a cube with three arrows, and draws it on a flat screen by dividing by the distance | perspective; a colour as three numbers |
| 11 | `best-line` | The best line | Die beste Gerade | lays a line through points that do not fit, as a shadow in space | |
| 12 | `layers` | Pictures made of layers | Bilder aus Schichten | takes any matrix apart into turn, stretch, turn, and builds a photo from a few layers | layers |
| 13 | `lab` | Picture Lab | Bildlabor | straightens, recolours and takes apart an own photo, and saves it | |

## Phase Details

### Phase 1: Foundation
**Goal**: Everything the chapters stand on works and is tested before any content is written.
**Depends on**: Nothing (first phase)
**Plans**: 5 plans (measurements: `phases/01-foundation/01-FINDINGS.md`)

Plans:
- [x] 01-01: Solution and C# library: arrows, 2 x 2 matrices with the way from here to there, matrices of any size, solving with steps, with tests
- [x] 01-02: Web shell: host, `/LinearAlgebra` base path, English and German, layout, start page
- [x] 01-03: The plane: arrows to drag, a grid that a matrix moves, endless lines, a figure, movement
- [x] 01-04: The matrix box, numbers in both languages, shared controls, self-check page and probe
- [x] 01-05: Publish script and deployment guide

### Phase 2: Arrows
**Goal**: The visitor adds, stretches and mixes arrows and can predict the result.
**Depends on**: Phase 1
**Plans**: 3 plans

Plans:
- [x] 02-01: Browser tests for experiments. Chapter 1, Arrows: right and up, adding as walking, stretching, the column of two numbers. Also sets the pattern and the rules for the text of all chapters. The owner reads it before the next one is written
- [x] 02-02: Chapter 2, Mixing two arrows: how much of each, every place has exactly one mix, two arrows on one line reach only that line
- [x] 02-03: Chapter 3, Shadows: how far one arrow goes along another, right angles, length, the dot product

### Phase 3: Matrices
**Goal**: The visitor sees a table of four numbers and knows what it does to the plane, and the other way round.
**Depends on**: Phase 2
**Plans**: 5 plans

Plans:
- [x] 03-01: Chapter 4, Moving the whole plane: the columns are the places of the two unit arrows; turning, stretching, mirroring, slanting; a letter F that moves along
- [x] 03-02: Chapter 5, One move after the other: turn then slant is not slant then turn; why rows meet columns
- [x] 03-03: Chapter 6, How much area?: the parallelogram, doubled, flipped, flattened to a line
- [x] 03-04: Chapter 7, The way back: undoing, why a flattened plane cannot be brought back, and why a picture is drawn backwards
- [x] 03-05: Chapter 8, Two equations, one place: lines that cross, meet nowhere or lie on each other; the same as mixing; elimination step by step for three unknowns

### Phase 4: Further
**Goal**: The famous ideas, each found by the visitor before it gets its name.
**Depends on**: Phase 3
**Plans**: 6 plans. Chapters 10 and 12 have two each, because space and layers need something in the library and in the browser first

Plans:
- [x] 04-01: Chapter 9, Arrows that keep their direction: the hunt, the same move again and again, rabbits and the golden ratio
- [x] 04-02: The stage for space: arrows and matrices with three numbers, three.js bundle and stage from the Fourier project, a cube to tip over by quarter turns
- [x] 04-03: Chapter 10, Into space: 3 x 3 matrices, perspective as dividing by the distance, colours as places in a cube
- [x] 04-04: Chapter 11, The best line: squares that shrink, the shadow on a sheet in space (chapters 3, 8 and 10)
- [ ] 04-05: Layers (SVD) in the library, exact for small matrices and fast enough for pictures; pictures into C# and back
- [ ] 04-06: Chapter 12, Pictures made of layers: turn - stretch - turn, patterns of rows and columns, a photo from 1, 5, 20 and 80 layers, and what it is not good for. **Needs a photo that may be published: ask the owner for one of their own before it begins**

### Phase 5: Picture Lab
**Goal**: The visitor improves a photo of their own and knows why each step works.
**Depends on**: Phase 4
**Plans**: 4 plans (shared design first: `phases/05-picture-lab/05-DESIGN.md`)

Plans:
- [ ] 05-01: Picture library in C#: four corners to a matrix, straightening, colour matrices, layers for three colours, and a sample with known corners, so that everything can be measured
- [ ] 05-02: The workbench: load a photo, drag four corners, straighten, compare before and after, save
- [ ] 05-03: Turning, mirroring, colours and layers, in any order; long work in portions with progress and cancel
- [ ] 05-04: Chapter 13: the text around the workbench in both languages, published

### Phase 6: Polish and Ship
**Goal**: v1.0 is live and reachable from the menu.
**Depends on**: Phase 5
**Plans**: 4 plans

Plans:
- [ ] 06-01: Phone layout, keyboard and screen reader, reduced motion, Firefox and Safari, a real phone
- [ ] 06-02: Start page, glossary, preview of a shared link, all thirteen chapters read in a row
- [ ] 06-03: Release package, deployment by the owner, live check in both languages
- [ ] 06-04: "Full Stack" menu entry and icon in the `ChamundisPage` repository. Pull first. Pushing and copying to the server are the owner's steps

## Decisions

| Date | Decision | Reason |
|------|----------|--------|
| 2026-12-27 | The course ends with a Picture Lab for own photos | Owner |
| 2026-12-27 | Thirteen chapters, up to SVD | Owner |
| 2026-12-27 | Same frame as the Fractals project, copied from its commit c598005 | It is the newer of the two siblings: arrows to drag, movement and the chapter tests exist already. Its folder had unfinished work in it on this day, so copy from the commit, not from the files |
| 2026-12-27 | C# also calculates the pixels, no WebGL for photos | Measured: 1.9 million pixels are straightened in 91 ms, a preview in 10 ms |
| 2026-12-27 | Vectors are columns, and the columns of a matrix keep one colour each through the whole course | "Where do the two unit arrows go?" is the one question that explains all the rules |
| 2026-12-27 | Layers are shown as an idea, not sold as compression | Measured: the saved file does not get reliably smaller, and JPEG is far better |
| 2026-12-28 | The package for the server is built when chapter 2 is finished and checked | Owner, after chapter 1 had been approved. Before that: wait. Built on the same day from f3f176b, with chapters 1 and 2. Copying it to the server is the owner's step |
| 2026-12-28 | Every chapter gets a browser test that stays in the repository (`tools/try/`) | Until now only throwaway scripts noticed exchanged rings or a slider that changes the wrong number (01-04) |
| 2026-12-28 | Chapter 1 is approved as it is, and is the pattern for the other twelve | Owner. That includes its length of about 1,100 to 1,200 words and the controls beside the plane in wide windows |
| 2026-12-28 | Chapter 5 is called "Eine Bewegung nach der anderen" in German | "Eins nach dem anderen" is already a heading in chapter 1, which is approved. The English title stays. Changed on the pages with 03-02 |
| 2026-12-28 | Chapters 4 to 6 show moves on a letter F. A picture made of pixels comes in chapter 7 | Only there it matters that a picture consists of pixels |
| 2026-12-29 | In space, the three numbers are right, up and forward, away from the viewer | The third one then means "how far in front of you" everywhere, and dividing by it makes the perspective picture that the lab needs |
| 2026-12-29 | The third arrow is white, with its letter | Calculated: no fifth colour can be told apart from the other four by people who confuse red and green, or blue and yellow, as well as `ColourTests` demands |
| 2026-12-29 | The perspective picture of chapter 10 is calculated by our own rule and not by three.js | Dividing by the distance is what the chapter is about |
| 2026-12-30 | Chapter 11 says "which few numbers come closest" and not "which few of them" | The layers of chapter 12 are new numbers and not a choice of the old ones |

## Progress

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Foundation | 5/5 | Complete | 2026-12-28 |
| 2. Arrows | 3/3 | Complete | 2026-12-28 |
| 3. Matrices | 5/5 | Complete | 2026-12-29 |
| 4. Further | 4/6 | In progress | - |
| 5. Picture Lab | 0/4 | Not started | - |
| 6. Polish and Ship | 0/4 | Not started | - |
