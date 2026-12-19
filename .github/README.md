# Open Extracts

This is a mod for [Single Player Tarkov](https://www.sp-tarkov.com/).

This mod gives you configurable options for how extracts behave.

This is a server-only mod. Client based extract options are not within the scope of this mod. Examples of these are flare extract options and code extract options.

## Features:

- Make extracts available no matter what side of the map you spawned.
- Updates the percentage that random extracts are available.
- Updates CO-OP extracts to be useable via payment (like cars).
- Updates no-backpack extracts to be useable with backpacks.
- Updates cliff extracts to be useable without a paracord, red rebel, and with an armored rig.
- Sets a maximum hold time for extracts.
- Web-based configuration UI.

_\*All options are disabled by default._

## To Install:

1. Decompress the contents of the download into your root SPT directory.
2. Configure the mod using the web UI at `http://<server-address>/open-extracts` (requires the SPT server to be running), or edit `SPT_Runtime/user/mods/Refringe-OpenExtracts/config.json` directly.

If you experience any problems, please [submit a detailed bug report](https://github.com/refringe/spt-open-extracts/issues).

## To Build Locally:

This project is built with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

To build the project locally:

1. Clone the repository.
2. Run `dotnet build -c Release` in the project root.
3. The distributable zip will be created at `bin/Release/dist/Refringe-OpenExtracts.zip`.
