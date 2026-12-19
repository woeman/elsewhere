# Shared pieces for the web worlds

## The Commuter (`commuter.js`)

Every web world shows **The Commuter**, Elsewhere's default warlock: the same rigged model the
Unity game uses (`unity/Assets/Elsewhere/Resources/Models/Commuter/Commuter.glb`, the Lite one,
about 13 MB), with the nightcap, the newspaper, the floating teacup and the detached feet on their
light tethers.

`commuter.js` plays his four clips (Idle, Walk, Run, Cast) the way `GltfWarlock.cs` does in Unity:
idle, walk and run blended by real ground speed, the clip rate stretched to the speed, his own soft
studio light (when given the renderer) so he looks the same in every world, and the
spell meshes (`FX_` parts) hidden except while he casts. The tuning numbers are copied from
`GltfWarlock.Tune()`, so a world written here ports to C# without retuning.

```js
// in index.html, before the world's module:  <script src="commuter.js"></script>
const C = ElsewhereCommuter.create(THREE, GLTFLoader, { height: 1.75, renderer });
parent.add(C.root);            // faces +Z, feet at y = 0; a hooded stand-in shows until he loads
C.update(dt, { speed: 2 });    // m/s on foot; { pose: 'ride' } in a saddle, on a board or a deck
C.cast(() => fire());          // the Earl Grey Catastrophe; the callback runs at the release frame
```

Where it looks for the model, in order: a `<meta name="elsewhere:commuter" content="url">` on the
page (published previews use it for their own copy), the world's own `models/Commuter.glb`,
`preview/shared/models/Commuter.glb`, then the Unity copy at
`../../unity/Assets/Elsewhere/Resources/Models/Commuter/Commuter.glb` (which works when the repo
is served from its root). Published previews carry `models/Commuter.glb` beside the page.

Each world keeps an identical copy of `commuter.js` beside its `index.html` so its folder can be
published alone. Edit this one, then run `preview/shared/sync-commuter.sh`.

Worlds with vendored three.js also carry `vendor/GLTFLoader.js` and
`vendor/BufferGeometryUtils.js` from the same three.js release, with their imports pointed at
`./three.module.min.js` (MIT, see the vendor folder's licence).
