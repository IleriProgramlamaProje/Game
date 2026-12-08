#!/bin/bash
# Sinematiklerin seçilen anlarını telefon boyutunda (450x800) PNG olarak kaydeder; görsel doğrulama içindir.
# Kullanım: araclar/sinematik/kareler.sh ch01_s03:2,8,22 ch01_s05:5
# Kareler game/.godot/testler/kareler/<sahne>-<saniye>.png olarak yazılır. Pencere açılır, ekran gerekir.
# GODOT değişkeni verilmezse projenin .tools klasöründeki Godot kullanılır.
set -e
KOK="$(cd "$(dirname "$0")/../.." && pwd)"
ARAC="$(cd "$KOK/.." && pwd)/.tools"
GODOT="${GODOT:-$ARAC/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64}"
if [ -d "$ARAC/godot-data" ]; then
  export XDG_DATA_HOME="$ARAC/godot-data" XDG_CONFIG_HOME="$ARAC/godot-config" XDG_CACHE_HOME="$ARAC/godot-cache"
fi
cd "$KOK/game"
timeout 600 "$GODOT" --audio-driver Dummy --resolution 450x800 --path . res://Testler/HikayeTesti.tscn -- --kareler "$@" 2>&1 \
  | grep -E "KARE|ERROR|Exception|Unhandled" | grep -v -E "EditorSettings|resources still in use"
