# Third-Party Credits — Patch.gg Toolbox Effects (URP Port)

The shader math, procedural grass architecture, and elemental VFX designs in `Assets/ThirdParty/Patch/PatchEffects/` are adapted to Unity 6 Universal Render Pipeline (URP 17.6.0) from the following open repositories on Patch.gg (`https://patch.gg`):

1. **Fire (`patch/fire`, v1.2.1)**
   - Author: Patch (`https://git.patch.gg/patch/fire.git`, commit `4d6ee79b7bce072bc0515cfa1e787536e8b0eaf2`)
   - License: Code **MIT**; Demo Art **CC0 1.0 Universal**
   - Adapted into: `Shaders/PatchFire3D.shader`

2. **Soil and grass (`patch/soil-and-grass`, v1.0.3)**
   - Authors: mohamedachrefelouafi / Chiro Visuals (Soil Studio `https://github.com/achrefelouafi/GrassSystemThreeJS`, MIT) & Patch (`https://git.patch.gg/patch/soil-and-grass.git`, commit `a644e99d1848444d75568b48b33234d957afbdbe`, MIT / CC0-1.0)
   - Adapted into: `Shaders/PatchGrassBlades.shader`, `Shaders/UnsInstancedMeadow.shader`, `Shaders/PatchDynamicMatter.shader`, and `MochiGrove.TitanMission.Integration.PatchMeadowGrassRenderer`

3. **Elements (`patch/elements`, v1.0.8)**
   - Authors: Humpalumps (Ultra Elements `https://github.com/Humpalumps/ultra-elements`, MIT) & Patch (`https://git.patch.gg/patch/elements.git`, commit `46c41423a0bc5afadb766b3ffa14b0e286cca64a`, MIT)
   - Adapted into: `Shaders/PatchElementalSpell.shader`, `Shaders/PatchArcaneRing.shader`, `Shaders/PatchEnergyBeam.shader`, `Shaders/PatchFireball3D.shader`, `Shaders/PatchIceCrystal.shader`, `Shaders/PatchEarthRock.shader`, `Shaders/PatchWaterFluid.shader`, `Shaders/PatchWindFunnel.shader`, `Shaders/PatchLightJudgment.shader`, `Shaders/PatchVoidSingularity.shader`, and procedural 3D geometry in `PatchElementMeshFactory.cs`

4. **Elemental abilities (`patch/abilities`, v1.0.5)**
   - Authors: mohamedachrefelouafi / Chiro Visuals (Elemental Sandbox, MIT) & Patch (`https://git.patch.gg/patch/abilities.git`, commit `cf546c57a1df5f32c92e2da93b1347cc299aa8f2`, Code MIT / Demo Art CC0-1.0; only MIT shader math used, no Mixamo/unlicensed models included)
   - Adapted into: `Shaders/PatchGroundDecal.shader`, `Shaders/PatchElementalSpell.shader`, `Shaders/PatchArcaneRing.shader`, `Shaders/PatchEnergyBeam.shader`, and `Shaders/PatchDynamicMatter.shader`
