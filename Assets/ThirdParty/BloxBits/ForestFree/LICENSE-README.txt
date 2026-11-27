Stylized Nature Pack (Free)
===========================

Thanks for grabbing the pack!

19 stylized nature assets for Roblox: trees, a bush, rocks, grass, flowers and forest props
to dress a small scene.

This is the free version. The full pack has 569 assets: every tree shape, pines, birches,
wisterias and bamboo, many more flowers, plants, mushrooms and rocks, water plants, cliffs
and stone paths, camp pieces, and colour variants of the trees, plants and rocks.

Getting it into Roblox Studio
-----------------------------

1. Go to File > Import 3D and pick Stylized_Nature_Pack_Free_All.fbx. That brings in every asset at
   once, already textured and laid out in groups. If you only want a few, take them from the
   Individual folder instead.
   Give the import a little time. The file holds a lot of assets and their textures, so Studio
   can take a few minutes on it and may look frozen while it works. Let it finish. Importing
   one file at a time is the smoothest way.
2. IMPORTANT - run Setup_Nature.lua once after importing. Open it in any text editor, copy
   everything, paste it into Studio's Command Bar (View > Command Bar) and press Enter.

What the script does, and why:

- Leaves. The crowns of the broadleaf trees, birches and saplings are made of leaf cards that
  are meant to be seen from one side only. Studio's importer switches DoubleSided on for
  them, which lights the backs of the leaves upside down and makes the whole crown look dark
  and heavy. The script switches it off on those leaf parts and gives them their light green
  tint (pines and wisterias are left as imported).
- Pieces together. A tree that comes as a trunk and leaves (pines, birches, saplings,
  wisterias) and a bush with berries or blossoms are put in one Model each, so they move as
  one thing.
- Pivots. Studio gives an imported tree Model the pivot of the whole file, far from the tree,
  and leaves every part's pivot lying on its side, so the move and rotate handles come out
  tilted. The script stands every pivot upright, on the ground in the middle of the asset,
  and puts every tree's pivot at the foot of its trunk.
- Anchored. Imported parts are not anchored, so on Play a tree would fall apart, trunk and
  leaves each their own way. The script anchors every part of the pack and turns CanCollide
  off on the trees' leaf parts, so players walk under a crown instead of bumping into it.
  (If you want a piece to move or fall in your game, un-anchor that one afterwards.)

It only touches parts that have the names of this pack's assets, and you can run it again any
time you import more of the pack. The leaves can be fixed by hand too: select the leaf parts
and untick DoubleSided in Properties.

The textures are already inside every FBX. They are in the Textures folder as well, in case
you use another engine or a part ever shows up grey in Studio.

Good to know
------------

- Everything is sized in studs for Roblox characters: the big trees are 25 to 50 studs tall,
  a flower is about 2.
- A tree comes in as a Model: its trunk and its leaf parts (one or many). Move, rotate and
  scale the Model, not the parts.
- Leaves, flowers and grass use textures with transparency.
- Most small props (flowers, rocks, logs, mushrooms, camp pieces) share two small textures,
  so a whole forest floor costs very little memory.

Using another engine
--------------------

These are ordinary FBX files, so they open in Blender, Unity, Godot and Unreal as well. They
were laid out for Roblox, so elsewhere you may have to rescale them and turn them to your
engine's up and forward axes. The leaf cards need alpha (cutout or blend) and backface
culling turned ON to look as intended.

What's inside
-------------

Flowers (2)
  Flower_Daisy_A, Flower_Tulip_Red

Grass, ferns and ground plants (5)
  Clover_Patch_A, Fern_A, Grass_Patch_A, Grass_Tuft_A, Plant_Leafy_A

Water plants and stepping stones (1)
  Lily_Pad_A

Bushes (1)
  Bush_Plain_A

Mushrooms (1)
  Mushroom_Red_A

Logs, stumps and forest litter (3)
  Branch_A, Log_A, Stump_A

Rocks (3)
  Rock_Boulder_A, Rock_Flat_A, Rock_Medium_A

Pines (1)
  Tree_Pine_B

Broadleaf trees and saplings (2)
  Sapling_A, Tree_Medium_A


License
-------

You can use these assets in as many personal or commercial projects as you like, Roblox
games included, and change them however you want. Just don't resell or share the files
themselves, on their own or inside another asset pack or model library (that includes the
Roblox Creator Store). Credit isn't required, but it's always appreciated!

Found something broken or missing? Leave a comment on the pack's itch.io page and I'll fix
it.
