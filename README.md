# Friend Cannon

<!-- download -->
![Friend Cannon](Best/1.jpg)

## Download
**[Windows](https://github.com/shoopapa/friend-cannon/releases/latest/download/FriendCannon-Windows.zip)** or **[Mac](https://github.com/shoopapa/friend-cannon/releases/latest/download/FriendCannon-Mac.zip)**. Everybody needs the same version.

- **Windows:** unzip the whole folder, run `Friend Cannon.exe`. If Windows warns about an unknown app: More info, Run anyway. Allow it on private networks when the firewall asks.
- **Mac:** unzip, open the app. If macOS blocks it: System Settings, Privacy & Security, Open Anyway. Allow the local network when it asks.
- **Together:** one person picks Host a game. Everybody on the same network sees it in the list, or types the host's IP (shown in the host's pause menu). There is no built-in internet play.

The builds are unsigned, and were made and tested on a Mac: the Windows version has not been run on a PC yet.
<!-- /download -->
Climb into a cannon, get fired at a giant, rip it apart with your bare hands. 1 to 8 players on the same network.

## How to play
1. Walk to the cannon and press **E** to climb in.
2. Look around: the dotted line shows where you will fly. It turns gold when it is on target.
3. Press the **right mouse button**. Three seconds later you fly.
4. Steer into the warm, glowing spot on the giant and **hold the left mouse button** to pull. If it flashes red, let go for a moment.
5. The rope always winches you back. You can't die, so just jump in.

On deck: hold the left mouse button on the **winch** while a friend hangs out there and they pull faster. Carry the thing that glows on deck to the cannon and press E, then climb in with it.
The line at the top always says what the giant needs next, and a ring or arrow points at it.

## Controls
| | |
|---|---|
| W A S D, space | walk and jump, steer in the air |
| Mouse | look, aim from inside the cannon |
| E | climb in or out, load what you carry, reel yourself in while flying |
| Left mouse (hold) | carry, haul the winch, turn the cannon, pull while hanging on |
| Right mouse | light the fuse; throw what you carry |
| Tab, Esc | help, menu |

## The five giants
1. **The harbour.** Pull the four hatches off the ship that swallowed the lighthouse, break the lamp with the anvil, blow it up with the gas bottle. Nothing attacks until the first hatch is off.
2. **The quarry.** Pull four buttons off the Weatherman's coat (not while his arms are crossed), warm him with the gas bottle, give him the umbrella.
3. **The frozen lake.** Tell the Pilot three times, in his ear, that he is not an aeroplane. Pull both sleeves down, then show him a real bird.
4. **The rooftops.** Every singer holds what they want in their mouth. Fly it in while the mouth is open. The last one wants people.
5. **Above the clouds.** Pull the chains off the Moon, bring the mattress, land on the Moon and hold on.

Waves: jump, or hold on to the cannon. Animals bite out the fuse: throw them off. A hit can jam the cannon: push it straight. Friends who stand still don't make the fight harder.

## Building
`./build.sh win` builds for Mac and Windows. `./test.sh name -level 1 -bots 3 -quit 60 -shots 5` plays hidden and silent; `-speed 2.5 -once` plays faster and stops when the boss is beaten.

Credits are in CREDITS.md.
