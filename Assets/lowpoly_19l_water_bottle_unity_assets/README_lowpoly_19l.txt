LOW-POLY 19 L WATER BOTTLE + PUMP (Unity-ready source assets)

Files
- lowpoly_19l_water_bottle_pump.glb : recommended, preserves separate scene nodes and materials.
- lowpoly_19l_water_bottle_pump.obj + .mtl : fallback OBJ version; keep the two files together.
- PumpButtonAnimator.cs : small optional Unity example for animating the button.

Scale and style
- Units: meters, Y-up (Unity convention). Bottle diameter is about 0.29 m at the widest molded ribs.
- Bottle height to the neck is about 0.53 m; total height including pump is about 0.83 m.
- The jug uses a 14-sided rotational profile. Pump components use 7-12 sides.
- Flat/faceted shading is intentional; geometry is not smooth-shaded.

Separate parts / important node names
- BottleBody, BottomFoot, NeckRim
- NeckAdapter, AdapterFlange, AdapterGrip_01 ... AdapterGrip_12
- IntakeTube, PumpBaseCollar, PumpLowerRing, PumpStem, PumpStemRing
- PumpHousing, ButtonSeat, PumpButton, Spout, SpoutRoot, SpoutTip

Button animation
- PumpButton is a separate GLB node. Its origin/pivot is at the bottom of the blue button.
- Animate its local position along local -Y to press it, then return to its starting position.
- Suggested press travel: 0.01-0.02 m. The included C# script uses a short down/up motion.

Unity import
- For GLB, use a glTF importer such as glTFast. Import as a hierarchy/prefab and keep the PumpButton node.
- For OBJ, import the OBJ and MTL together. If the importer combines groups, use the GLB version for the separate button node.
- The bottle material is translucent blue. In Unity URP/HDRP/Built-in, set the material Surface Type/Rendering Mode to Transparent if the importer does not map the GLB alpha automatically.

Notes
- Stylized game-ready approximation based on the supplied reference image, not a manufacturing/CAD model.
- No logos or labels are included.
