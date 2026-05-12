# Script Modules

This project is being organized around the current 2D turn-based battle flow.

- `Battle`: turn order, speed queue, and current-turn indicator behavior.
- `Unit`: unit runtime data, registry, and 2D unit visuals.
- `Skill`: skill configuration, skill selection, targeting, and settlement.
- `Buff`: reserved for future buff/debuff runtime logic.
- `UI`: battle HUD, HP/turn bar UI, skill buttons, fire UI, and battle log UI.
- `Scene`: scene bootstrapping and non-battle scene controllers.
- `Config`: ScriptableObject data definitions used by units and battle setup.

Current compatibility rule: class names are kept as-is while files move, so Unity scene/component references keep their existing script GUIDs.
