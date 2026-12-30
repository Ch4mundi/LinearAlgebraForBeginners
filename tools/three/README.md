# three.js bundle

The app loads three.js from its own server, as one file with only the parts it uses. The finished file
is in the repository, so building the app needs no Node.

Run this after changing `entry.js` or a version in `package.json` (Node 22, macOS or Linux):

```sh
npm ci            # after a version change: npm install
npm run build
```

It writes two files to `src/LinearAlgebra.Web/wwwroot/js`. Commit both:

- `three.bundle.js`
- `three.LICENSE.txt`: the MIT licence requires it to be passed on together with the code

The versions are exact, so the same input always gives the same file.
