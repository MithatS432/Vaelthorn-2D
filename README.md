# ⚔️ Vaelthorn 2D

**Single-player 2D card battle game** — 4 kingdoms, 3 rows, 2 lives. Choose your kingdom, pick your king's power, and outplay your rival round by round!

![Unity](https://img.shields.io/badge/Unity-6000.7.1f1-black?logo=unity)
![Platform](https://img.shields.io/badge/Platform-Windows-blue)
![Render](https://img.shields.io/badge/Render-URP%202D-orange)
![Status](https://img.shields.io/badge/Status-Complete-brightgreen)

<p align="center">
  <img src="Assets/Gameplay%20Video%20Gif/VaelthornGameplay.gif" width="720" alt="Vaelthorn 2D gameplay"/>
</p>

---

## ⬇️ Download

**[Download Vaelthorn 2D for Windows](https://github.com/MithatS432/Vaelthorn-2D/releases/latest)**

1. Download `Vaelthorn.zip` and extract it
2. Run `Vaelthorn-2D.exe`

---

## 🎯 Core Gameplay Loop

- Choose your kingdom, your rival's kingdom and one of 3 difficulty levels
- Pick one of your king's 3 powers before the cards are dealt
- Start with 10 random cards, at least 2 of them weather. New rounds do not refill your hand
- Play one card per turn into the melee, ranged or siege row, use your king's power, or pass
- The higher total power wins the round, and the loser's life gem shatters
- Winning or losing a round sets off your kingdom's own trait
- Lose both lives and the battle is over

---

## 🧠 Core Systems Overview

### 🏰 Kingdoms (KingdomData / DeckBuilder)

- 4 kingdoms with 39 cards each, all with their own art, and every one with its own quote
- A new 38-card deck for every match: 24 soldiers, 3 heroes, 3 spies, 5 weather cards and 3 decoys
- Every kingdom has its own king's powers, round traits, heroes and hero arrival effect

| Kingdom | Playstyle | After Winning a Round | After Losing a Round |
|---------|-----------|-----------------------|----------------------|
| **Valtherion Empire** | Soldiers in the same row make each other stronger | **Spoils of War:** takes 3 cards from the enemy's deck | **War Tribute:** seizes 1 random card from the enemy's hand |
| **Eldoria Kingdom** | Heals wounded units and strengthens its allies | **Evergreen:** its 4 strongest troops stay on the field | **Second Spring:** its 2 strongest fallen soldiers return to its hand |
| **Drakmor Kingdom** | Shields its units and outlasts every blow | **Rekindled Forge:** soldiers in hand gain 3 power, it draws a card, and its king's power is ready again | **Avalanche:** buries 1 random card of the enemy's hand and leaves a blizzard over the enemy's melee row |
| **Noxmire Dominion** | Curses its enemies and calls back the dead | **Grave Harvest:** the enemy's 3 strongest fallen soldiers fight for Noxmire | **Withering Curse:** soldiers in the enemy's hand lose 4 power |

---

### 👑 King's Powers (KingAbilityData / AbilityRules)

- 12 powers, 3 for each kingdom
- One use per match, and using it takes your turn
- The rival gets a random power of its own kingdom

| Power | Kingdom | Effect |
|-------|---------|--------|
| **Imperial Banner** | Valtherion | Units in one of your rows gain 3 power |
| **Executioner's Order** | Valtherion | Destroys your rival's strongest unit |
| **Tactical Retreat** | Valtherion | Takes a unit back into your hand with 2 more power |
| **Verdant Blessing** | Eldoria | All your units gain 2 power |
| **Secret Paths** | Eldoria | Draws a card from your deck |
| **Arrow Storm** | Eldoria | Every unit on your rival's side loses 3 power |
| **Runeforged Steel** | Drakmor | One of your units gains 8 power |
| **Shield Wall** | Drakmor | Each of your units below 8 power rises to 8 |
| **Thunder Barrage** | Drakmor | The strongest unit in each of your rival's rows loses 5 power |
| **Raise the Fallen** | Noxmire | Your strongest fallen soldier returns to its row |
| **Creeping Plague** | Noxmire | Units in one of your rival's rows lose 3 power |
| **Whispered Treason** | Noxmire | A rival unit with 4 power or less joins your side |

---

### 🃏 Card Types (Card / Match)

| Card | What It Does |
|------|--------------|
| **Soldier** | Fights in its own row: melee, ranged or siege |
| **Partner soldiers** | Two partners in the same row double each other's power |
| **Support soldiers** | Call a random soldier or spy from your deck to the field. Two are picked at random for every match |
| **Hero** | Brings its own skill. No weather or king's power can touch it |
| **Spy** | Fights for your rival, but draws you 2 cards |
| **Decoy** | Takes a soldier or spy from your side back into your hand |
| **Weather** | Changes the battlefield for both sides |

---

### 🦸 Hero Skills (HeroRules)

| Hero | Kingdom | Row | Power | Skill |
|------|---------|-----|-------|-------|
| **Sir Aldric** | Valtherion | Melee | 8 | Your troops in the melee row gain 1 power while he stands |
| **Royal Champion** | Valtherion | Melee | 9 | Guards the strongest troop in your melee row until the round ends |
| **High Commander** | Valtherion | Ranged | 10 | The weakest troop in each of your rows gains 2 power |
| **Siege Marshal Varek** | Valtherion | Siege | 12 | The strongest unit in your siege row gains 3 power |
| **Sir Thalor** | Eldoria | Melee | 8 | Calls a soldier with 5 power or less from your deck |
| **Sylvara** | Eldoria | Ranged | 9 | Your rival's strongest troop loses 5 power |
| **Elarion the Ancient** | Eldoria | Siege | 10 | The strongest unit in your siege row stays for the next round |
| **Forest Guardian** | Eldoria | Melee | 12 | No weather can reach your melee row while the guardian stands |
| **Hildrun Runesmith** | Drakmor | Ranged | 8 | Your weakest troop rises to 8 power |
| **Sigrun Frostblade** | Drakmor | Melee | 9 | Troops in your rival's melee row lose 2 power |
| **Garrum Forgefather** | Drakmor | Siege | 10 | Every soldier in your hand gains 1 power |
| **Borin Stonefist** | Drakmor | Melee | 12 | Crushes the weakest troop in your rival's melee row |
| **Abbess Nerissa** | Noxmire | Ranged | 8 | Gains 1 power for each soldier in your discard pile, up to 5 |
| **Lady Vespera** | Noxmire | Siege | 9 | Drains 3 power from your rival's strongest troop |
| **The Gravekeeper** | Noxmire | Melee | 10 | Raises your strongest fallen soldier with 5 power or less |
| **Hollow King** | Noxmire | Melee | 12 | Your rival's troops lose all the power they gained |

---

### 🌩️ Weather System (WeatherData / WeatherRules / SkyEffects)

- Blizzard, Ashfall and Quagmire stay until the round ends or the sky clears
- Thunderstorm and Dawn Signal play out in the middle of the board, then go to the discard pile

| Weather | Effect |
|---------|--------|
| **Blizzard** | Melee troops on both sides fight with a power of 1 |
| **Ashfall** | Ranged troops on both sides lose 3 power |
| **Quagmire** | Siege units on both sides sink to a power of 3 at most |
| **Thunderstorm** | Lightning destroys the strongest troop on the battlefield, on either side |
| **Dawn Signal** | All weather ends, and your troops that stood in it gain 2 power |

---

### 🤖 AI System (RivalBrain / Recruit / Tactician / Strategist)

- Every difficulty is a different algorithm, not the same one with other numbers
- No cheating: the rival never looks at your hand or at the order of a deck

| Difficulty | Algorithm | How It Plays |
|------------|-----------|--------------|
| **Easy** | Weighted random choice | Better moves are more likely, but it never saves cards for the next round |
| **Medium** | One-move evaluation | Weighs what its moves change on the board right now and saves cards by fixed rules |
| **Hard** | Monte Carlo simulation | Plays about 400 matches to the end in its head per move and keeps the option that wins most often |

---

### 🖥️ UI & Feedback

- Cards glide slowly across the board, and the chosen card is shown large on the right
- Scores rise step by step with a floating number, an effect and a sound
- Life gems crack and shatter when a round is lost
- Each kingdom's heroes land with their own effect and sound
- Discard piles can be opened to see every card in them
- One-time tutorial that can be skipped
- Pause menu with master volume, sound effects and a visual effects toggle

---

### ⚙️ Architecture

#### 🧩 Design Patterns

- Rules written in pure C#, in an assembly with no Unity references
- Data-driven design with ScriptableObjects (kingdoms, king's powers, round traits, weather)
- Strategy pattern for the three AI opponents
- Event-driven communication between cards, board and turns
- Component-based UI
- Match rules and AI covered by unit tests

---

#### 🧠 Performance Strategy

- The AI thinks in small time slices across frames, so the game stays smooth while it plans
- Simulated matches run on reused copies instead of new ones
- Card art packed into compressed sprite atlases
- Sounds preloaded instead of being loaded on first play

---

## 🎮 Controls

| Input | Action |
|-------|--------|
| **Left Click** | Choose a card, click again to play it |
| **Right Click** | Put the chosen card back |
| **Right Click on a discard pile** | Open / close it |
| **ESC** | Pause |

---

## 🛠️ Tech Stack

- Engine: Unity **6000.7.1f1**
- Language: C#
- Rendering: Universal Render Pipeline (2D)
- Input: Unity Input System
- UI: Unity UI (uGUI) + TextMeshPro
- Testing: Unity Test Framework (NUnit)
- Target Platform: Windows

---

## 📸 Screenshots

<p align="center">
  <img src="Assets/Screenshots/01-ChooseKingdom.png" width="400" alt="Choosing a kingdom"/>
  <img src="Assets/Screenshots/02-ChooseDifficulty.png" width="400" alt="Choosing a difficulty"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/03-KingsPower.png" width="400" alt="Choosing a king's power"/>
  <img src="Assets/Screenshots/05-CardPreview.png" width="400" alt="A chosen card shown on the right"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/06-HeroSirAldric.png" width="400" alt="Sir Aldric arriving on the battlefield"/>
  <img src="Assets/Screenshots/04-Thunderstorm.png" width="400" alt="Thunderstorm"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/09-Blizzard.png" width="400" alt="Blizzard"/>
  <img src="Assets/Screenshots/08-DawnSignal.png" width="400" alt="Dawn Signal"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/07-RoundWon.png" width="400" alt="A round won"/>
  <img src="Assets/Screenshots/10-Victory.png" width="400" alt="Victory"/>
</p>

---

## 📦 Opening the Project

1. Install [Git LFS](https://git-lfs.com) before cloning, because the art and sounds are stored with it
2. Clone the repository and open it with Unity **6000.7.1f1**
3. Import [Magic Effects FREE](https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933) from the Unity Asset Store. Its license does not allow sharing it here, and some start screen effects are missing without it
4. Open `Assets/Scenes/StartScene.unity` and press Play

The start screen music and the card flick sound come from Pixabay and Mixkit. Their licenses do not allow sharing the files here, so they are missing from this copy. The released build has them.

---

## 🚀 Status

- Full match flow from the start screen to the result screen
- 4 kingdoms with their own cards, heroes, king's powers and round traits
- 5 weather cards, spies, decoys, partner and support soldiers
- 3 AI opponents with different algorithms
- Tutorial, pause menu and settings
- VFX and audio feedback implemented

---

## 📂 Main Scripts

- Match
- MatchSide
- Card
- HeroRules
- AbilityRules
- TraitRules
- WeatherRules
- RivalBrain
- Recruit
- Tactician
- Strategist
- KingdomData
- DeckBuilder
- StartScreen
- MatchBoard
- PlayerTurn
- CardTable
- CardView
- AbilityPicker
- Tutorial
- PausePanel
