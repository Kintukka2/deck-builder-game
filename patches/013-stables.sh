#!/usr/bin/env bash
# The mount cards: attack (val1), health (val2) and text. The rules are in Mounts.cs.
# Pictures and effects are borrowed from the port's spells until there is art. Safe to run repeatedly.
# Usage: 013-stables.sh <project-dir>
set -euo pipefail
SPELLS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Spells.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"

rows="$(mktemp)"
# mount <Steed> <name> <cost> <attack> <health> <rarity> <picture> <burst> <text>
mount() {
  local key; key="$(echo "$1" | tr '[:lower:]' '[:upper:]')"
  printf '\t{"ID":"Spell_Mount_%s","Steed":"%s","Name":"!!SPELL_NAME_MOUNT_%s","IconAtlas":"CardArtAtlas","SpriteName":"%s","FrameAtlas":"","FrameSpriteName":"","Faction":"Universal","ScriptName":"GearCard","VizOverride":"ATKBonus","Particles":"%s","CanFuse":"False","BaseSalePrice":"10","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"%s","Desc":"!!SPELL_MOUNT_%s"},\n' \
    "$1" "$1" "$key" "$7" "$8" "$6" "$3" "$4" "$5" "$key" >> "$rows"
  sed -i "/name=\"!!SPELL_NAME_MOUNT_$key\"/d; /name=\"!!SPELL_MOUNT_$key\"/d" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!SPELL_NAME_MOUNT_$key\">$2</entry>" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!SPELL_MOUNT_$key\">$9</entry>" "$NAMES"
}
mount Raptor      "Swift Raptor"       1 3 0 2 Spell_IncredibleEgg Spell_Burst "Rider gains +&lt;val1&gt; Attack."
mount Triceratops "War Triceratops"    2 0 8 2 Spell_DoorOfStrength Spell_DoorOfStrength_Burst "Rider gains +&lt;val2&gt; Defense."
mount Ankylosaur  "Armored Ankylosaur" 2 0 3 3 Spell_SpiritTorch Spell_SpiritTorch_Burst "Rider gains +&lt;val2&gt; Defense and takes 2 less Damage when attacked."
mount Pterosaur   "Storm Pterosaur"    2 2 0 3 Spell_FallingStar Spell_FallingStar_Burst "Rider gains +&lt;val1&gt; Attack. When it attacks a creature, deal 2 Damage to the opposing Hero."
mount Tyrannosaur "Tyrannosaur"        3 6 6 4 Spell_Volcano Spell_Volcano_Burst "Rider gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense."

sed -i '/"ID":"Spell_Mount_/d' "$SPELLS"
sed -i "1r $rows" "$SPELLS"
rm -f "$rows"
[ "$(grep -c '"ID":"Spell_Mount_' "$SPELLS")" = 5 ] || { echo "patch 013 failed to apply" >&2; exit 1; }
