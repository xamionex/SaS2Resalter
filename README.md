# SaS2Resalter

Loader for custom edits for Salt and Sacrifice, to be used with Resalinator

Made with https://github.com/xamionex/SaltAndSacrificeBepInExTemplate

## Spell scripts

Cast scripts are read from `spell_defs.json` and `spell_scripts.json` in the loader config folder.
The editor writes both files on Apply. Invalid files are logged and ignored.

## Skill tree override

A custom skill tree at `SkillTree/data/skilltree.zsx` in the loader config folder is loaded at
startup instead of the game file and hot-reloaded when the game is not on a mission. A missing or
invalid override falls back to the game file. Trees over 500 nodes are rejected because the save
format stores only 500 unlock slots; disabled nodes (type -1) are skipped and guarded in
`SkillTree.GetCanUnlock`.

## Credits

- [Salt and Sanctuary: Desalinated](https://www.nexusmods.com/saltandsanctuary/mods/9) by
  ZephyrusGreene for the data format, affix and action effect reference, and the recompiled
  tools that informed this loader.
- Jamezila (Ska Studios) for sharing the original Skill Tree Editor, Character Animator and Map
  Editor tools used as reference.
