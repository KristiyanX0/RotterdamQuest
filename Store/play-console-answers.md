# Answers for the Play Console forms

Check them once more before you send them: you are the ones who sign.

| Form | Answer |
|---|---|
| Privacy policy | Link to the published `privacy-policy.md` (add a contact e-mail first) |
| Ads | No |
| App access | Everything is available without an account |
| Data safety: collected or shared data | None by the game itself. Location and camera are processed only on the phone |
| Data safety: Google Play Services for AR | See Google's ARCore page about data safety before answering |
| Location permission | Only while the game is open. No background location |
| Full-screen intent | Not used (it was removed) |
| Target audience | 18 and over is the safe choice, because places on the route serve alcohol |
| Content rating | Mild fantasy violence; references to alcohol (beer filter, taverns); location is not shared with others |

## Files
- `icon-512.png`: app icon
- `feature-1024x500.png`: feature graphic
- `screenshots/`: phone screenshots, 1200 x 2400 (Google allows at most twice as high as wide)

## What only you can do
1. Create the Google Play developer account and pay its fee.
2. Create the signing key: Unity > Project Settings > Player > Publishing Settings > Keystore Manager. Keep the file and
   the password in a safe place outside the repository.
3. Unity > Tools > Rotterdam Quest > Build Google Play Bundle, then upload `Builds/RotterdamQuest.aab`.
4. New personal accounts must first run a closed test; the Play Console shows how many testers and days are needed.
