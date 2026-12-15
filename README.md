# SaS2Resalter

Loader for custom edits for Salt and Sacrifice, to be used with Resalinator

Made with https://github.com/xamionex/SaltAndSacrificeBepInExTemplate

## Spell scripts

Cast scripts are read from `spell_defs.json` and `spell_scripts.json` in the loader config folder.
The editor writes both files on Apply. Invalid files are logged and ignored. Cast scripts run the
`cast` event synchronously, schedule `tick` and `expire` events while the caster is alive, and run
`hit` once per cast and enemy when a cast-owned projectile, effect or direct damage command hits
an enemy. `hit_target()` returns the hit enemy id.

## Value expressions

`ValueExpr.cs` contains the shared Desalinated expression parser and evaluator for numbers,
keywords, arithmetic, comparisons, `and`/`or`/`not`, ternary expressions, parentheses and the
`min`, `max`, `abs`, `sqrt`, `floor`, `ceil`, `round`, `clamp` and `pow` functions. It matches
the Rust implementation and runs the shared `value_expr_vectors.json` fixture.

## Skill tree override

A custom skill tree at `SkillTree/data/skilltree.zsx` in the loader config folder is loaded at
startup instead of the game file and hot-reloaded when the game is not on a mission. A missing or
invalid override falls back to the game file. Trees over 500 nodes are rejected because the save
format stores only 500 unlock slots; disabled nodes (type -1) are skipped and guarded in
`SkillTree.GetCanUnlock`.

## Character class override

`rules/charclass.json` in the loader config folder overrides the 8 starting classes and can
append custom classes after them. Each class carries 13 localized titles, 11 loot item names,
5 consumable slots, 9 starting stats and 3 class skill unlocks. The loader applies the file
after `ClassCatalog.Init`, resolves item names through the loot catalog, clamps skill ids to
the loaded skill tree, keeps the previous valid data on invalid files, and hot-reloads from
the main menu.

## Credits

- [Salt and Sanctuary: Desalinated](https://www.nexusmods.com/saltandsanctuary/mods/9) by
  ZephyrusGreene for the data format, affix and action effect reference, and the recompiled
  tools that informed this loader.
- Jamezila (Ska Studios) for sharing the original Skill Tree Editor, Character Animator and Map
  Editor tools used as reference.
