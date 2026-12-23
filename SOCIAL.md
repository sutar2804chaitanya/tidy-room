# Tidy Room social play

## Home and navigation

[Five-screen preview](Captures/Navigation/Overview.png) · [Play Mode checks](Captures/Navigation/PlayMode.txt)

Home opens on the next campaign room. The large green button goes straight to its story and Start button. The progress bar shows the best attempt. Starting a room resets item positions. Daily Tidy stays directly below the main action. No sign-in, leaderboard, or invitation interrupts either path.

| Destination | Primary action | Secondary information |
|---|---|---|
| Home | Play the current room or Daily Tidy | Coins, stars and the daily streak. Seven dots show progress within the current seven-day cycle. Tap the streak for weekly missions. |
| Play | Choose a room from My Rooms | Browse all six chapters, replay cleared rooms or select timed mode. Back returns to Home. |
| Friends | Enter or copy a friend code | Compare scores and shared streaks. |
| Leaderboard | Check world rank | See the top five and personal rank. The Friends tab shows the friends-only comparison. |
| Profile | Choose one of four local Pip avatars | View progress, coins, keepsakes and best streak. Open Shop, Album, story notes or Settings. |

The navigation bar remains available on Home, Friends, Leaderboard and Profile. The room picker and gameplay have their own controls. The avatar is stored on the device and does not appear on other players' boards.

### What to validate before expanding

Observe a new player starting the bedroom, a returning player finding the daily room, and a pair finding each other's scores. Record wrong taps and whether players find missions and settings without hints. Check the shortest phone layout and a tall phone with one hand. The next decision is whether the streak button makes rewards easy enough to discover. Keep friend challenges, country rankings, weekly events and seasonal competitions out of the main navigation until the core flows have been tested with players.

## Product decisions

These are hypotheses to test with players. No customer interviews have been conducted.

| Player need | First release behavior | Acceptance check |
|---|---|---|
| Relax without competition | Keep Play, story notes, missions and saves available offline. Join is optional. | A first-time player finishes a room without opening a leaderboard. |
| Compare scores fairly | Sum each campaign room's best percentage, up to 2,400. Rank ties equally. Show the top five plus the player's rank. | Replaying a room with a lower score, spending coins or inviting friends cannot raise the score. |
| Play with people I know | Copy a code, send it through a channel the player chooses, then enter it under Add friend. | Both players see the relationship on refresh. No address book or contact upload. |
| Have a reason to return | Show current and best local login streaks. Friends build a shared streak when both open or refresh the board on consecutive UTC days. | Repeated visits count once. A missed day resets the shared count without taking coins away. |
| Earn something for an invite | The first valid new connection made by entering a code awards 25 coins to each eligible account. Each account can earn 250 total. | A copied code alone pays nothing. Duplicate, reverse and self entries pay nothing. Refresh delivers the inviter's coins. |

## Local testing

Use Node 26 from the project root. Run `node Tools/social.test.mjs` for the in-memory service tests. With Unity closed, `node Tools/social.playmode.mjs` runs a disposable server and the saved Home scene in Play Mode. The two seeded profiles are test fixtures. See [the test captures](Captures/Social/Review.png).

For interactive local testing run `node Tools/social.mjs` and launch the Unity Editor with the environment variable `TIDY_LOCAL_BOARD=1`. The server listens on loopback port 8787 and saves to Logs/tidy-social.sqlite. The social profile is tied to the local save. The player publishes the score when joining or reopening the board. Use Refresh to see changes.

## Before public launch

The service is a local prototype. A public release needs a hosted service with HTTPS and a full POST endpoint in Assets/_Project/Resources/Tidy/LeaderboardUrl.txt. No public endpoint is configured. Unconfigured players can see personal stats and weekly missions.

Prioritize account recovery, server verification of gameplay, referral abuse limits, request throttling, and removing or blocking connections. Scores currently come from the client. Local reset loses the anonymous identity and does not remove a remote record. Implement remote deletion and review the consent and retention flow before inviting real users. Load-test ranking queries before scaling. Defer contact discovery and public names until players demonstrate a need.

## Customer validation

Recruit casual solo players, pairs who already play together, and competitive puzzle players. Include low-end Android devices and people using larger text. Observe each group without coaching. Ask them to explain their score, find a friend, claim a reward, recover after losing connectivity and explain when a streak ends. Ask solo players what felt distracting.

Proposed pilot criteria are at least 8 of 10 pairs completing an invite unaided, at least 8 of 10 players correctly explaining rank versus coins, and no duplicate payouts or lost progress. Compare day-seven return and first-room completion against a group without the feature. Investigate any drop in completion before expanding. These are proposed measures, not observed results.
