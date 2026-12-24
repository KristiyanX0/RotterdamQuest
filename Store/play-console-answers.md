# Answers for the Play Console forms

Check them once more before you send them: you are the ones who sign.

| Form | Answer |
|---|---|
| Privacy policy | Link to the published `privacy-policy.md` (add a contact e-mail first) |
| Ads | No |
| App access | Everything is available without an account |
| Data safety: does the app collect data? | **Yes**, because of Google Play Services for AR. [Google's list](https://developers.google.com/ar/develop/play-safety-label): User IDs, Device or other IDs, Diagnostics and other app performance data, App interactions. Purposes: Analytics and App functionality. Collected, not shared. Encrypted in transit: yes |
| Data safety: location, photos and camera | Not collected: they are processed only on the phone |
| Data safety: can users ask for deletion? | We keep no data. The data at Google belongs to the Google account of the player |
| Location permission | Only while the game is open. No background location |
| Precise location declaration (required from 27 January 2027) | The game turns the page when the player is within 18 metres of a landmark and shows the player on a street map during the whole walk. Approximate location can be off by more than a kilometre, and the location button gives only one position |
| Trader status | Every new account must declare it. A free game without advertisements and purchases is usually not a trader, but you must decide |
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
4. New personal accounts (created after 13 November 2023) must first run a closed test: at least 12 testers who stay in it for
   14 days without a break. They should really play, Google asks about it. After that you apply for production.
5. Publish `privacy-policy.md` on a public web page (not a PDF and not a document that others can edit).
