# Spec Delta

## Purpose

Defines the visual language and screen layouts of the menus so the title, mode selection, watercraft setup and circuit ranking screens share one recognizable, gamepad-first look derived from the reference screenshots.

## ADDED Requirements

### Requirement: Main menu presentation

The main menu SHALL show Championship, Time Trials, Stunt Mode, 2P VS and Options as a centered vertical stack of 5 green gradient bars with thin white/green borders and bold condensed uppercase white text, over a live 3D water/sky/jetski background.

#### Scenario: Selected entry
- **WHEN** the player moves focus to Time Trials
- **THEN** that bar's label turns lime/yellow-green while the other four labels stay white

#### Scenario: Live background
- **WHEN** the main menu is shown
- **THEN** the water, sky, jet ski and buoys behind the bars are rendered from the live 3D scene, not a static image

### Requirement: Watercraft Select layout

Watercraft Select SHALL have a green title bar reading WATERCRAFT SELECT with (A) ENTER and (B) GO BACK hints, 4 black watercraft thumbnails, a WATERCRAFT SETTINGS panel with NORMAL/CUSTOM tabs and three sliders, and a large cyan rider-preview panel with the rider name.

#### Scenario: Select a watercraft
- **WHEN** the player moves selection to the third thumbnail
- **THEN** that tile gets a green border and a 1P marker and the preview panel shows the matching rider and craft

#### Scenario: Show tuning
- **WHEN** the player opens the CUSTOM tab
- **THEN** HANDLING (LIGHT↔HEAVY), ENGINE (DASH↔TOP END) and GRIP (LOOSE↔TIGHT) are shown as horizontal gradient bars with a yellow marker at the current value

### Requirement: Circuit Ranking layout

The Circuit Ranking screen SHALL use a teal/cyan plate with a CIRCUIT RANKING header, 4 rows of rank number, watercraft thumbnail, rider name and POINTS value, and a bottom POINTS NEEDED TO ADVANCE line.

#### Scenario: Show rankings
- **WHEN** a circuit race ends and the ranking is shown
- **THEN** the first-place rank is highlighted green and the bottom line shows the exact points needed for the next round

### Requirement: Shared menu theme

All menu screens SHALL share one visual language: glossy dark-teal/green gradient plates, thin white/green borders, bold condensed uppercase white labels, a lime/yellow-green accent for selection and values, a mottled purple backdrop for submenus and cyan gradient preview panels.

#### Scenario: Switch screens
- **WHEN** the player goes from the main menu to Watercraft Select and then to Circuit Ranking
- **THEN** the same plate borders, label typography and accent color are used on all three screens

### Requirement: Original derivation

Menu text SHALL be English and the visuals MUST be an original derivation of the reference screenshots: no Nintendo/Kawasaki logos, no copied fonts, rider names or exact artwork.

#### Scenario: Rider names
- **WHEN** the preview panel shows a rider
- **THEN** it uses one of the game's own 4 rider names, not a Wave Race 64 character name

### Requirement: Visible controller hints

Menu title bars SHALL show the current gamepad actions (A ENTER, B GO BACK) and tabbed screens MUST indicate LB/RB tab switching.

#### Scenario: Enter watercraft select
- **WHEN** the Watercraft Select screen appears
- **THEN** (A) ENTER and (B) GO BACK are visible in its title bar
