# Warlock Walks

The Commuter (the warlock in the striped dressing gown) walks through five of the web realms by himself.
Nothing to click, very few words, made to be left on with the sound off.

| Page | Realm |
|---|---|
| `sepia-gloaming-v2.html` | Sepia Gloaming: the orchid grove, the tar viaduct, the belfry, the abbey, the stones above the trees |
| `blackreach-sunken-mycelium.html` | Blackreach: the great bridge, the silent city, the mirror lake, the causeway, the glass bridge |
| `stillness-of-the-void-orbital.html` | Stillness of the Void: five tiny worlds round a black sun |
| `cathedral-of-the-pale-peak.html` | Cathedral of the Pale Peak: the meadow and the altar |
| `cenote-of-the-bleeding-root.html` | Cenote of the Bleeding Root: the path, the shrine, the heart |
| `index.html` | **The tour**: plays the five one after another, with a black fade between |

## Watching

Open it over http (not as a file), for example `index.html?watch=1&style=long`.

| Style | What it is | Tour length |
|---|---|---|
| `long` | The long walk: every place, three or so cameras in each | about 15 minutes |
| `wide` | From far off: a nearly still camera, and he is small in it | about 3½ minutes |
| `wander` | At his heels: close behind him, no other cameras | about 3½ minutes |

The tour and each realm page take the same address options as the other watch pages (`preview/shared/watch.js`):
`watch=1`, `style`, `tv=1`, `chapter`, `from`, `seed`. They send the same messages. On the tour, `chapter` and `from` count realms.
`&fine=1` turns off the extra edge smoothing, for a slow machine (it draws about half as many pixels).

`<realm>.html?warlock=1` is the realm to walk yourself, seen from behind him. With no options, a page is the original realm.

## How it is put together

- `../../realms/original/gemini/` holds the originals, untouched.
- `build.mjs` makes the pages from them: it puts in the script tags and the small changes listed in `patches.mjs`, and stops with
  an error if a piece of text it needs to change isn't there exactly once. Run `node preview/warlock-walks/build.mjs` after
  changing `patches.mjs` or the length of a walk (it also writes the lengths into `tour.js`).
  The built pages are committed, so nothing needs building to play them.
- `walk.js` is the shared kit: it puts him in, steers him with the realm's own controls and collision, and runs the cameras.
- `<realm>.js` is that realm's walk: where he goes and what the camera does, in plain lists.
- `tour.js` runs the tour.

While he is being watched, the realms draw at full resolution with no dithering or square pixels. Their colours are left alone.

The untouched Gemini pages that `build.mjs` reads (`realms/original/gemini/`) are on the branch `claude/project-thread-2mwcn9`,
not here yet: they are only needed to rebuild these pages.
