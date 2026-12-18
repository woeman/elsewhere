# The trireme goes here (the main vessel)

Will's Meshy "Ancient Trireme Sailing Vessel" is the player's main ship. Until its file is here, the
drawn longship stands in, with the same magic steering, portal and colliders.

1. In Google Drive, download `Meshy_AI_Ancient_Trireme_Sailing_Vessel_20261007_texture.zip` (about 125 MB) and unzip it.
2. Rename the model file `Trireme.glb` (or `Trireme.fbx`) and, if there is a separate colour picture,
   rename it `Trireme_texture.png`.
3. Drag them into this folder in Unity's Project window (Assets > Elsewhere > Resources > Models > Trireme).
4. Press Play. The ship at the jetty is now the trireme, about 17 m from bow to stern
   (`TriremeLength` in `Scripts/Vehicles/Longship.cs`; raise or lower it to taste). Every part gets a collider.
   If the bow points backwards, set `ModelYaw` in the same file to 180.

The `.gitattributes` beside this file sends these files through Git LFS, because the model is over
GitHub's 100 MB limit for a normal file. To commit it, Git LFS must be installed on the computer that
pushes (`git lfs install` once), then commit and push as usual on the claude/warlock-unity-stage1 branch.
