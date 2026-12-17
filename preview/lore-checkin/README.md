# Lore check-in preview (PROPOSED)

A private preview of Elsewhere as a lore-heavy idle check-in. Not merged, not live. The 3D fairy flight preview is shelved on `preview/fairy-flight` and left as it was.

Open `index.html` on a phone. While you are away the knight writes a page about every 45 minutes, crosses into a new realm every few pages, and notes what he finds. When you check in you see a painted screen of the realm he is in, read his new pages, then sit with him and pick one reply. Progress is saved in the browser (localStorage key `elsewhere.lorecheckin.v1`). Preview buttons at the bottom of the check-in let time pass or start over.

## Canon kept
- Always helmed; face and skin never shown or described; no bare hand.
- No name. Never speaks aloud: pages are written in his journal, other scenes are told by a narrator through gesture and objects.
- Nothing hints that the helm is empty. The name of his old order (a proposal) is not used.

## Where the words come from
- Grok realm lore for the Drowned Orchard, Saltwake, Glass Court, Hush Gate and Moth House, taken from commit 461dbe2 on `grok/realm-lore` (the branch head and `grok/checkins` hold placeholders only).
- Grok proposals 03, 06, 07, 08 and 10, cut into short pages.
- ChatGPT's check-in screen journal text (the ferry page) and reply-screen options.
- A few bridging pages written by Claude from ChatGPT's paintings; each says so on the page.

Changed for canon: Saltwake 2 (eyes), Saltwake 6 (tasting) dropped, Hush Gate 3 (empty helm) and 4 (speaking) dropped, handprints made gauntlet prints, reflections show helm and plate, Moth House "armour filled with wings" rumour dropped, proposal 03 bare-hand scene and proposal 06 eye-slit line left out.

## Paintings (from Will's Drive, folder Elsewhere; made by ChatGPT)
- Drowned Orchard: check-in and reply screen paintings (knight painted in), keyart, mood sheet panels, medallion, tavern paper "The Low Bell".
- Sepia Gloaming, Cathedral of the Pale Peak, Chloro-Spire Abyss: keyart and mood sheet panels (landscapes, no knight).
- Saltwake, Glass Court, Hush Gate, Moth House: medallions only.
- Empty slots, no painting yet: The Ash Road, Vale of the Turning Ash, The Impossible Shores, The Ashen March.
- No pages or paintings yet: Cenote of the Bleeding Root, Blackreach, Stillness of the Void.

Images were cropped (text in the UI screens cut off) and compressed to JPEG for phones. No art was generated for this preview.
