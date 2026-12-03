# Иконки предметов, снастей и улова

Папка содержит готовые PNG для игры «Омут»:

- **Наживки (`32x32`):** `item_worm.png`, `item_spoon.png`, `item_spoon_phosphor.png` (в игре `item_phosphor_spoon.png`), `item_maggot.png`, `item_dough.png`, `item_glow_leech.png` (исходники SVG в `design/src/liza/items/`).
- **Удочки (`64x64`):** `item_rod_bamboo.png`, `item_rod_telescopic.png`, `item_rod_spinning.png`, `item_rod_feeder.png`, `item_rod_magnetic.png`, `item_rod_mystic.png` (исходники SVG в `design/src/liza/items/`).
- **Предметы и снаряжение (`*_hd.png` → обрабатываются скриптом `tools/make_icons.py` в `128x128`):** `item_coins_hd.png`, `item_diary_pages_hd.png`, `item_lantern_hd.png`, `item_map_hd.png`, `item_scrap_hd.png`, `item_thermos_hd.png` (плюс версии `32x32` без суффикса `_hd`).
- **Мусор и сундук (`tools/make_catch_items.py`):** `boot.png`, `bottle.png`, `can.png`, `plastic_bag.png`, `tire.png`, `chest.png`.

Настройки импорта (`Sprite (2D and UI)`, PPU 32/64/128, Point/Bilinear, без сжатия) автоматически выставляются скриптом `game/Assets/Editor/ArtImportSettings.cs`.
