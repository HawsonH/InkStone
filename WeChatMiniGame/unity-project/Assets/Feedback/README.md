# Game Feedback

`InkStone.Feedback` owns presentation-only music, sound and Android haptics. Bootstrap holds one controller and AudioListener. Scene code receives `ISceneFeedback` through its navigation context; handles expire with navigation and never own game rewards or saves.

Music and Effects route to separate exposed mixer parameters. Audio begins in Start after saved preferences arrive. Haptics use Android View.performHapticFeedback without override flags, respecting system touch-feedback settings. Unsupported platforms are silent. Android preset 16 falls back to LONG_PRESS below API 30.

Install/repair: `InkStone/Feedback/Install or Repair Feedback`. Existing profile tuning and scene transforms are retained. Validate: `InkStone/Feedback/Validate Feedback`.

Tool contact requires new effective work. Carving/polishing/waxing pulses are limited to 80/120/180 ms respectively. A single device pulse wins per frame, with completion taking priority. Background/focus changes clear pending pulses; overlay entry stops contact but keeps music running.

Physical Android feel must be verified on a device. Editor tests only verify trigger routing and scheduling.
