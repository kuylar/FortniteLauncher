Simple wrapper script around [`legendary`](https://github.com/Heroic-Games-Launcher/legendary) to launch Fortnite in
Steam under Linux without having to depend on Heroic as a background process.

> [!NOTE]
> This is an independent personal project, and is not affiliated with Steam, Epic Games, Fortnite, EasyAntiCheat, or any
> other company that it depends on.

## Tested

![Lobby screenshot, with the Steam overlay visible](https://github.com/kuylar/FortniteLauncher/blob/meow/docs/screenshot.png?raw=true)

- In-game recording
- Steam overlay
- Honestly those were the two things I wanted personally so there isn't anything else
- Updating the game
  - > [!NOTE]
    > If you play Save the World, you won't be able to join the Save the World lobby after an update. To fix this,
    > prepend `FNLAUNCHER_STW_ENABLED=true` to your launch settings.

## Not tested

- Installing the game
    - Currently it's recommended to install the game first using either Heroic or `legendary`, and then set the Steam
      shortcut.

## Usage

> [!IMPORTANT]
> Make sure you've set up your system for EasyAntiCheat! This project doesn't set up or check for EAC compatibility!
> Read more at [Epic's documentation](https://www.easy.ac/support/articles#linux-setup)

Install the latest release, and configure as follows:

1. In Steam, add *anything* as a non-Steam game.
2. Open the game Properties window
3. Set target to the `legendary` binary.
4. For launch options, add the following:
   `LEGENDARY_CONFIG_PATH=/path/to/your/legendary/config/dir /path/to/FortniteLauncher/binary %command%`
    - To enable Feral GameMode:
      `LEGENDARY_CONFIG_PATH=/path/to/your/legendary/config/dir /path/to/FortniteLauncher/binary gamemoderun %command%`
    - To enable Gamescope (recommended for in-game recording to work):
      `LEGENDARY_CONFIG_PATH=/path/to/your/legendary/config/dir gamescope [gamescope arguments] -- /path/to/FortniteLauncher/binary %command%`
    - Feel free to mix both
5. In the Compatibility tab, select a Proton version you prefer. **Without this, you will most likely get an EAC
   error**.

## Why?

Launching through a Heroic shortcut works fine, but from time to time, Steam forgets that the game is running (because
the Heroic launch command exits quickly), and personally I couldn't get the in-game recording to work with it.

## Why in C#? This could be a simple bash script!

it was 12AM as I decided to write the initial version of this and I just didn't think that would be possible. might
rewrite as a bash script later.

## Could this work on Windows?

Theoretically, yes, since from what I can tell, `legendary` also supports Windows. However, I do not plan to support it
myself. If it works, good for you, if it doesn't, too bad!