POLYMORPH - where to put PixelLab art (optional; the game runs with placeholder shapes)

Characters  ->  Resources/Characters/{Key}/{anim}.png   (sprite sheet, already filled in)
  sheet = 8 rows top->bottom: east, north-east, north, north-west, west, south-west, south, south-east
          square frames left->right. idle.png = the 8 rotations (1 column).
  (also works: Resources/Characters/{Key}/{anim}/{direction}/frame_000.png ...)
  Key:   Blade  Arcane  Ranger
         Chaser_R  Chaser_P  Chaser_G      (R = red/Blade, P = purple/Arcane, G = green/Ranger)
         Shooter_R/P/G  Tank_R/P/G  Splitter_R/P/G  Mini_R/P/G  Boss_R/P/G
  anim:  idle  walk  attack  hurt  death
  direction: south south-east east north-east north north-west west south-west
  (PixelLab "rotations" folder also works as idle: {Key}/rotations/south.png ...)

VFX  ->  Resources/VFX/
  orb_P.png (Arcane bullet)  arrow_G.png (Ranger arrow)  slash_R.png (Blade slash)
  bullet_enemy_R.png / _P / _G (enemy bullets)
  pickup_health.png  pickup_overclock.png

UI   ->  Resources/UI/
  frame_hp.png  frame_panel.png  button.png  arena_floor.png

Everything in these three folders is auto-imported as Point-filter pixel art (64 PPU).
