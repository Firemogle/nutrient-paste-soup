# Nutrient Paste Soup

RimWorld 1.7 mod by Firemogle.

Adds a two-cell kitchen worktable with a nutrient-paste tap on one end and a preparation counter on the other. It connects directly to the Vanilla Nutrient Paste Expanded (VNPE) network and prepares Vanilla Cooking Expanded (VCE) uncooked soups.

## Recipes

| Soup tier | Paste drawn from VNPE | Other ingredients |
|---|---:|---|
| Simple | 8 units | None |
| Fine | 12 units | None |
| Lavish | 15 units | None |
| Gourmet | 20 units | 7 VCE condiments |

The recipes produce the original VCE uncooked soup items. They retain the VCE electric-pot processing path, including its existing 10-soup output and processing time. Paste provenance is added to each uncooked soup's ingredient component so VCE's ingredient-transfer process can carry it into the cooked soup.

Recipe work amounts inherit the same vanilla/VCE recipe bases used by the corresponding VCE soup recipes. Fine, lavish, and gourmet cooking skill requirements match VCE soup preparation.

## Workstation

- Footprint: 2 x 1, rotatable.
- Tap and pipe-network connection: tap end.
- Pawn interaction cell: counter end.
- Room role: Kitchen.
- Out-of-role work-speed factor: 0.8, matching the vanilla stove.
- Uses VNPE's VNPE_NutrientPasteNet and PipeSystem.CompResource.
- Powered at 100 W, matching the VNPE nutrient-paste tap.

## Dependencies

- Harmony
- Vanilla Expanded Framework
- Vanilla Nutrient Paste Expanded
- Vanilla Cooking Expanded

## Build

Open `1.7/Source/NutrientPasteSoup/NutrientPasteSoup.csproj` in Visual Studio or build with MSBuild. Before building, populate `1.7/References` with the RimWorld 1.7 and mod dependency assemblies listed in `1.7/References/README.md`. These references are not committed because the game and mod assemblies are version-specific.

The project now follows BioDeathrest's relative-reference-folder approach rather than assuming a particular Steam installation path. The compiled assembly is written to `1.7/Assemblies/NutrientPasteSoup.dll`.

## Artwork

Four transparent directional textures are included under 1.7/Textures/Things/Building. The tap and counter swap sides in the directional variants to preserve the asymmetric workstation layout when rotated. The sprites are intentionally compact and should be visually checked in-game at normal zoom.

## Testing checklist

1. Confirm the station connects to a VNPE nutrient-paste network and reports its stored amount.
2. Confirm each bill is unavailable below its required paste amount and becomes available at the threshold.
3. Confirm simple/fine/lavish recipes consume no physical ingredients.
4. Confirm gourmet requires 7 items in VCE_Condiments.
5. Confirm each bill creates the corresponding VCE uncooked soup.
6. Confirm paste storage is reduced by exactly 8, 12, 15, or 20 units.
7. Confirm VNPE ingredient provenance is present on uncooked soup and transfers through the VCE electric pot to cooked soup.
8. Confirm kitchen room-role and cleanliness effects, plus the 0.8 work-speed penalty outside a kitchen.
9. Test all four rotations and verify the pawn stands at the counter end.
