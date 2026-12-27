# Linear Algebra for Beginners

**One-liner**: An interactive web app, in English and German, that leads from a single arrow to matrices, eigenvectors and SVD, and ends with a Picture Lab in which the visitor straightens, recolours and takes apart their own photo.

## Problem

Linear algebra is usually taught as rules for tables of numbers. Beginners learn to multiply rows by columns and never see that a matrix moves the plane. Once they see it, the rules explain themselves: the columns say where two arrows go, the determinant says how much area grows, the inverse is the way back. This app shows one idea at a time, lets the visitor try it at once, and then uses it: everything in the Picture Lab is made of steps the visitor has already done by hand.

## Success Criteria

- [ ] Someone without university maths can explain, after the core chapters, what the columns of a matrix say, why the order of two moves matters, what a determinant of 0 means, and when a system of equations has no solution
- [ ] Every chapter follows the same order: everyday picture, interactive experiments, then the formula in an expandable section
- [ ] In the Picture Lab, a visitor can load their own photo, straighten a sheet that was photographed at an angle, turn and mirror it, change its colours, see it built up from layers, and save the result
- [ ] Straightening is tested: in a sample with known corners, every point ends less than one pixel from where it belongs
- [ ] The lab says truthfully what layers are good for: they show how little a picture needs, but the saved file does not get reliably smaller (`phases/01-foundation/01-FINDINGS.md`)
- [ ] Every page exists in English and German; a missing translation fails the build
- [ ] Live at https://www.ch4mundi.net/LinearAlgebra and linked in the "Full Stack" menu

## Constraints

- C# on ASP.NET Core 10, .NET 10 only. Build with SDK 10.0.4xx (`~/.dotnet`), not the older one on the `PATH`
- The host serves pages and files. There is no API and no database: everything is calculated in the visitor's browser by our own C# (Blazor WebAssembly), also for whole photos. JavaScript only draws and passes values on
- Same frame as the sibling projects: copied from `../ComplexNumbersAndFractalsForBeginners` (commit c598005) and adapted, not shared. The 3D stage with three.js comes from `../FourierForBeginners` (commit 0b71847)
- Self-contained win-x64 package, IIS in-process sub-application under `/LinearAlgebra`, copied to the server by hand
- No CDN, no tracking, no upload: photos never leave the visitor's computer

## Out of Scope

- Accounts, databases, calculating on the server
- Proofs, abstract vector spaces, complex eigenvalues (the text only says that a turn has no direction of its own)
- Finding the corners of a sheet automatically, filters such as blur, AI models
- Machine learning and data tables beyond the best line through a few points
- Languages other than English and German
