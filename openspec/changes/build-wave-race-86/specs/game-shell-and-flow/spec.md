# Spec Delta

## Purpose

Defines the boot sequence, menu hierarchy, pause behavior and scene flow so the player can reach every game mode with a gamepad alone, without touching a keyboard or mouse.

## ADDED Requirements

### Requirement: Title screen and main menu

The game SHALL boot to a title screen and, on Start or A, show a main menu containing Championship, Time Trials, Stunt Mode, 2P VS and Options.

#### Scenario: Boot to main menu
- **WHEN** the player launches the game and presses A on the title screen
- **THEN** the main menu appears with all five entries and one has visible focus

### Requirement: Full gamepad menu navigation

Every menu SHALL be fully operable with a gamepad: D-pad or left stick moves focus, A accepts, B goes back and LB/RB switches tabs.

#### Scenario: Navigate backwards
- **WHEN** the player presses B on a submenu
- **THEN** the previous menu is shown with the previously selected entry focused

#### Scenario: Switch tabs
- **WHEN** the player presses RB on a tabbed screen
- **THEN** the next tab is shown and focus moves to its first selectable entry

### Requirement: Menu hierarchy

The menu SHALL follow the flow Title → Main Menu → Mode Setup → Race, with Watercraft Select, Course Select and Character Select reachable from the mode setup screens.

#### Scenario: Start a race from Championship setup
- **WHEN** the player confirms Championship, then a difficulty, then a watercraft and a course
- **THEN** the Race scene loads with those selections applied

### Requirement: Pause menu

During a race, Start SHALL pause the game and offer Continue, Retire, Start From Beginning and Quit The Game.

#### Scenario: Pause and continue
- **WHEN** the player presses Start during a race and then selects Continue
- **THEN** the race resumes from the same position and elapsed time

### Requirement: Scene flow and state cleanup

The game SHALL use Boot → Menu → Race scene order, and returning to the menu SHALL abandon any in-progress championship circuit.

#### Scenario: Leave a race
- **WHEN** the player selects Quit The Game from the pause menu
- **THEN** the Menu scene loads and no championship state is restored on the next race start

### Requirement: Options screen

The Options screen SHALL offer Name Change, See Records, Wave Conditions, Sound, Erase Course Records and Save And Load.

#### Scenario: Open options
- **WHEN** the player selects Options from the main menu
- **THEN** all six options are listed and the current values are visible
