# Legacy Unity material

The files under `Assets/` in this archive retain their original hierarchy, content and Unity metadata. The archive is outside the Unity project.

- `Assets/Musicmania/_CreatedScriptableObjects/QuestionDisks/` contains all 78 question assets.
- `Assets/Musicmania/_CreatedScriptableObjects/CategoryDisks/` contains the original category asset.
- Quiz covers and category images are kept locally in the Unity project's ignored `Assets/Musicmania/Artwork/` folder. Their Unity `.meta` files travel with the images so the archived references retain their original GUIDs.
- The original Canvas and disk prefabs, scenes and former screen collection are retained alongside those assets.
- The 47-question [Games.json](../../MusicQuiz/Assets/StreamingAssets/Games.json) and the separate [difficulty workbook](../../GamesMusicDifficulty.ods) remain at their original paths.

An initial name comparison identifies 45 matches between Games.json and the question assets. Of these, 15 disagree on the exact-title versus series setting. Two entries require a manual match. Keep both sources when evaluating the catalog format and migration rules.
