#!/bin/bash

cd $(dirname $0)

ID="DeviceOfHermes"

dotnet publish -c Debug -nologo

cargo build -r --target x86_64-pc-windows-gnu
RUSTFLAGS="-C link-arg=-Wl,-rpath,\$ORIGIN" cargo build -r --target x86_64-unknown-linux-gnu

if [ ! -d "$PWD/workshop/Analyzer" ]; then
	mkdir "$PWD/workshop/Analyzer/"
fi

if [ ! -d "$PWD/workshop/Assemblies/dependencies" ]; then
	mkdir "$PWD/workshop/Assemblies/dependencies/"
fi

if [ ! -d "$PWD/workshop/Assemblies/dependencies_native" ]; then
	mkdir "$PWD/workshop/Assemblies/dependencies_native/"
fi

mv "$PWD/src/Core/bin/Debug/net48/publish/$ID.dll" "$PWD/publish/$ID.dll"
cp "$PWD/publish/$ID.dll" "$PWD/workshop/Assemblies"

mv "$PWD/src/LimbufOfHermes/bin/Debug/net48/publish/LimbufOfHermes.dll" "$PWD/publish/LimbufOfHermes.dll"
cp "$PWD/publish/LimbufOfHermes.dll" "$PWD/workshop/Assemblies/HermesAssemblies"

mv "$PWD/src/ScrapOfHermes/bin/Debug/net48/publish/ScrapOfHermes.dll" "$PWD/publish/ScrapOfHermes.dll"
cp "$PWD/publish/ScrapOfHermes.dll" "$PWD/workshop/Assemblies/HermesAssemblies"

mv "$PWD/src/Caduceus/bin/Debug/netstandard2.0/publish/Caduceus.dll" "$PWD/publish/Caduceus.dll"
cp "$PWD/publish/Caduceus.dll" "$PWD/workshop/Analyzer/"

mv "$PWD/src/NetCoreRuntime/bin/Debug/net10.0/win-x64/publish/NetCoreRuntime.exe" "$PWD/publish/NetCoreRuntime.exe"
cp "$PWD/publish/NetCoreRuntime.exe" "$PWD/workshop/Executable/"

mv "$PWD/target/x86_64-pc-windows-gnu/release/liqtal_ffi.dll" "$PWD/publish/liqtal_ffi.dll" 2>/dev/null
cp "$PWD/publish/liqtal_ffi.dll" "$PWD/workshop/Assemblies/dependencies_native/"

mv "$PWD/target/x86_64-pc-windows-gnu/release/upldr.exe" "$PWD/workshop/Executable/upldr.exe" 2>/dev/null

mv "$PWD/target/x86_64-unknown-linux-gnu/release/upldr" "$PWD/workshop/Executable/upldr" 2>/dev/null

rm "$PWD/publish/$ID.zip"

cd "$PWD/publish/"
zip -q -r "$PWD/../$ID.zip" .
cd "$PWD/../"

mv "$PWD/$ID.zip" "$PWD/publish/$ID.zip"
