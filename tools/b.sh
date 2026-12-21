#!/bin/sh
# b.sh [test]: build.bat を呼ぶ
cd "$(dirname "$0")/../src" && cmd.exe //c "L:\\SteamLibrary\\steamapps\\common\\Rail of Mobius\\_jp\\src\\build.bat" $1 2>&1 | grep -iE "error|warning CS|エラー" ; ls -la ../build/${1:-.}/version.dll
