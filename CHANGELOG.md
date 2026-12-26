# KickLib changelog

[![NuGet](https://img.shields.io/nuget/v/KickLib.svg)](https://www.nuget.org/packages/KickLib)

All notable changes to this project will be documented in this file.

## [1.16.1](https://www.nuget.org/packages/KickLib/1.16.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.16.0...v1.16.1)
### Fixed
- A refused event subscription (for example 401, 403 or 429) returns a failed `Result` instead of throwing `InvalidOperationException`.

## [1.16.0](https://www.nuget.org/packages/KickLib/1.16.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.15.0...v1.16.0)
### Added
- A failed token refresh now says why: `RefreshFailureReason` (`TokenRejected`, `ClientRejected`, `Unavailable`, `UnexpectedResponse`) on `KickLibRefreshTokenException` and on the `KickLibRefreshTokenError` of the failed `Result`, together with the OAuth error code and description.
- `KickTokenResponse.RefreshExpiresIn`.
- `RevokeAccessTokenAsync`, `RevokeRefreshTokenAsync` and `RevokeTokenAsync` overloads taking the client id and client secret.
### Changed
- **POST and PATCH requests are no longer retried** on transient errors, as the server may already have processed them (for example a chat message would be sent twice).
- Custom implementations of `IKickOAuthGenerator` must add the three new revoke overloads.
- The revoke methods without client credentials are obsolete. Kick rejects them.
### Fixed
- Token revocation works again: Kick now requires the client credentials, and the hint parameter is named `token_type_hint`.
- Requests rejected at the same time refresh the access token only once per `ApiSettings`.
- A refresh response without a refresh token no longer clears the stored one.
- A successful response of the token endpoint that is not a usable token now returns a failed `Result` instead of throwing a JSON exception or clearing the tokens.
- The body of a successful token response is no longer copied into refresh error messages, so tokens do not end up in logs.
- A successful revocation now returns `true` as its value.
- A throwing `AccessTokenChanged` handler no longer loses the new refresh token.
- Waiting for a refresh started by another request respects the request's `CancellationToken`.

## [1.15.0](https://www.nuget.org/packages/KickLib/1.15.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.14.1...v1.15.0)
### Added
- Added .NET 11 (`net11.0`) target framework.
### Changed
- `Microsoft.Extensions.*` package versions are now selected per target framework, so older targets no longer require the 10.x packages (where not forced by `PuppeteerSharp`).

## [1.14.1](https://www.nuget.org/packages/KickLib/1.14.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.14.0...v1.14.1)
### Fixed
- Updated Kick WebSocket (Pusher) app key in `KickClient`, restoring real-time chat and event connections.
### Changed
- Updated dependencies: `JsonSubTypes` 2.2.0, `Polly` 8.8.0.
- Removed unnecessary `System.Net.Security` package reference.

## [1.14.0](https://www.nuget.org/packages/KickLib/1.14.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.13.0...v1.14.0)
### Added
- Added `ActiveGiftedSubscribers` field to `ChannelResponse` (Get Channels endpoint), returning `active_gifted_subscribers_count` from the API.
- Added new Ads API (`IKickApi.Ads`) with `CreateAdBreakAsync`, `GetAdBreakStatusAsync`, and `EnrollInAdsAsync`, backed by the new `ads:read` and `ads:write` scopes.
### Changed
- `ActiveSubscribers` on `ChannelResponse` now includes gifted subscriptions, matching Kick's `active_subscribers_count` behavior.
### Fixed
- Crashes on not-found video playback information endpoint response (404) are now handled gracefully, returning `null` instead of throwing an exception.
- Removed a redundant `ChannelRewards.CreateChannelRewardAsync(string title, int cost, ...)` overload that made calls with only `title`/`cost` ambiguous; the remaining overload now defaults `isEnabled` to `true` in `IChannelRewards` too, so existing 2-argument calls keep working unchanged.

## [1.13.0](https://www.nuget.org/packages/KickLib/1.13.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.12.0...v1.13.0)
### Added
- Added video playback information endpoint
- Added get channel videos (new) endpoint
### Changed
- Extended unofficial API `IApiCaller` interface with new method `SendRequestAsync` that allows sending requests without authentication.
  - If you have custom implementation, you need to update it accordingly.
### Obsolete
- Get videos by channel slug is now deprecated

## [1.12.0](https://www.nuget.org/packages/KickLib/1.12.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.11.0...v1.12.0)
# Changed
- Changed endpoint for unofficial Videos endpoint, now requiring `ChannelId` to get a video
## Obsolete
- Get video by ID is now deprecated

## [1.11.0](https://www.nuget.org/packages/KickLib/1.11.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.10.0...v1.11.0)
### Added
- Support for V2 Livestreams endpoint (`GET /public/v2/livestreams`) with cursor-based pagination
- New `GetLivestreamsAsync(string? cursor, int? limit, ...)` overload for simple V2 browsing
- New `GetLivestreamsAsync(GetLivestreamsRequest, ...)` overload for filtered V2 queries (category, language)
- New `LivestreamResponseV2`, `LivestreamBroadcasterUser`, `LivestreamChannel`, and `GetLivestreamsRequest` models in `KickLib.Models.v1.Livestreams`
- New `GetLivestreamsByUserIdsAsync(ICollection<long> userIds, ...)` for `GET /public/v1/users/livestreams` (active livestreams for up to 100 given user IDs)
- New `IDrops` API (`GetClaimsAsync`/`UpdateClaimsAsync`) for `GET`/`PATCH /public/v1/drops/claims` - retrieving and updating Drops campaign reward claims. Requires an organization-scoped OAuth app access token.
- New `IKickApi.Raw` escape hatch (`GetAsync`/`PostAsync`/`PatchAsync`/`DeleteAsync`) for calling Kick API endpoints that don't have a dedicated KickLib API surface yet, reusing the library's auth/versioning/pagination plumbing
### Deprecated
- `GetLivestreamsAsync(int? broadcasterId, ...)` - V1 endpoint is deprecated by Kick; use V2 cursor-based overloads instead
- `GetLivestreamsAsync(ICollection<int> broadcasterIds, ...)` - V1 endpoint is deprecated by Kick; use V2 cursor-based overloads instead

## [1.10.0](https://www.nuget.org/packages/KickLib/1.10.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.9.0...v1.10.0)
### Added 
- Support for Channel reward redemption endpoints
- Added more filtering options for Categories endpoints (supporting V2 endpoints)
### Changed
- Updated introspection to point to new OAuth introspection endpoint
- Extended channels with active/cancelled subscriptions
- Extended introspection with `TokenType` field

## [1.9.0](https://www.nuget.org/packages/KickLib/1.9.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.8.0...v1.9.0)
### Added
- Channel Rewards APIs
- Channel Rewards webhook events

### Changed
- Extended `GET /livestreams` response with profile picture

## [1.8.0](https://www.nuget.org/packages/KickLib/1.8.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.7.2...v1.8.0)
### Added
- Added .NET 10 support
- Extended `/channels` and `/livestream` endpoints to parse `custom_tags` field 
- Added official DELETE chat message endpoint
- Extended Categories response with `Tags` and `ViewerCount` fields
- Extended Gift webhook payload with `PinnedTime` fields
- Added `TimeoutDuration` for `TimeoutUserAsync` in Moderation API to ease timeout duration passing
- Added Examples

## [1.7.2](https://www.nuget.org/packages/KickLib/1.7.2) - [diff](https://github.com/Bukk94/KickLib/compare/v1.7.1...v1.7.2)
### Changed
- Improved working with HTTP Client to better utilize connection pooling
- Added HTTP transient errors retry policy to API calls
- Added IHttpClientFactory to OAuthGenerator

## [1.7.1](https://www.nuget.org/packages/KickLib/1.7.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.7.0...v1.7.1)
### Added 
- Added Kicks endpoints - full support for new Kicks endpoints and Leaderboards endpoint
- Added SubscribeToEvent to EventSubscriptions, to allow subscribing to single event
### Changed
- Improved interface docs 

## [1.7.0](https://www.nuget.org/packages/KickLib/1.7.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.6.2...v1.7.0)
### Added
- Added Delete Message for Unofficial API
- Added `KicksGiftedEvent` webhook event support
### Changed
- Extended `IApiCaller` with `HttpMethod` parameter for `SendAuthenticatedRequestAsync` method.
- Extended `SendMessageAsync` in Unofficial API to return sent message data (like ID and sender)
- Extended Unofficial API `AuthenticationSettings` to allow passing override Bearer token to bypass login flow
- Updated Puppeteer version to 20.x for Unofficial API on .NET 8 and above
### Remove
- Removed `PinnedMessageDeletedEvent` in Kick.Client as this event has no data (and it was confusing users)

## [1.6.2](https://www.nuget.org/packages/KickLib/1.6.2) - [diff](https://github.com/Bukk94/KickLib/compare/v1.6.1...v1.6.2)
### Added
- GetLivestreamAsync overload to get livestream for currently authenticated user
- Add KicksGifted event to Client
### Fixed
- Fixed data deserialization for NewSubscriptionEvent webhook event

## [1.6.1](https://www.nuget.org/packages/KickLib/1.6.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.6.0...v1.6.1)
### Added
- Extended listened topics for `KickLib.Client`
- Added retry policy for `BrowserClient`
- Added replies_to field to `ChatMessageSentEvent` webhook event
### Fixed
- Fixed listening for `SubscriptionEvent` event

## [1.6.0](https://www.nuget.org/packages/KickLib/1.6.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.5.1...v1.6.0)
### Added
- Support for `.NET Standard 2.1`
- Extended `GetLivestreamsAsync` to get livestreams by multiple `broadcasterIds`

## [1.5.1](https://www.nuget.org/packages/KickLib/1.5.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.5.0...v1.5.1)
### Added
- Reply message metadata to `KickLib.Client` Message data
- `CreatedAt` field to `ChatMessageSentEvent` webhook event

## [1.5.0](https://www.nuget.org/packages/KickLib/1.5.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.4.4...v1.5.0)
### Added
- Session-based browser client for unofficial API

### Changed
- Added proper handling for Unofficial API, when request fails due to Cloudflare protection
- Safe parsing of the authentication response to prevent exceptions when the response is not in the expected format.

## [1.4.3](https://www.nuget.org/packages/KickLib/1.4.3) - [diff](https://github.com/Bukk94/KickLib/compare/v1.4.2...v1.4.3)
### Added
- Added `KickLibRefreshTokenException` that is fired, when refresh token fails to refresh (usually because token expired or is invalid)
- Extended all Result classes with `KickLibHttpResponseError` object, which contains error details if the request failed, including original HTTP response message
- Added `GetUserAsync` to `Users` API to get single user by ID

## [1.4.2](https://www.nuget.org/packages/KickLib/1.4.2) - [diff](https://github.com/Bukk94/KickLib/compare/v1.4.1...v1.4.2)
### Changed
- Rolled back PuppeteerSharp version from 20.x to 14.0.0
  - This was done to ensure compatibility with `PuppeteerExtraSharp` library 

## [1.4.1](https://www.nuget.org/packages/KickLib/1.4.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.4.0...v1.4.1)
### Added
- Extended KickClient with `OnRewardRedeemed` event

## [1.4.0](https://www.nuget.org/packages/KickLib/1.4.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.3.0...v1.4.0)
### Added
- Support for new webhook Event Type `moderation.banned`
- Support for chat moderation endpoints
- Missing docs
- New `moderation:ban` scope
### Changed
- Fixed project warnings
- Updated README
- Updated NuGet packages to latest versions

## [1.3.0](https://www.nuget.org/packages/KickLib/1.3.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.2.2...v1.3.0)
### Changed
- KickLib constructor was changed to fit Dependency Injection pattern
  - To use "simple" constructor, use `KickApi.Create()` method
### Removed
- .NET 7 support

## [1.2.2](https://www.nuget.org/packages/KickLib/1.2.2) - [diff](https://github.com/Bukk94/KickLib/compare/v1.2.1...v1.2.2)
### Added
- Support for message reply (`ReplyToMessageAsUserAsync`, `ReplyToMessageAsBotAsync`)
- LivestreamMetadataUpdatedEvent webhook support
- More unit tests covering new webhook types

## [1.2.1](https://www.nuget.org/packages/KickLib/1.2.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.2.0...v1.2.1)
### Added
- Search channels by `slug`
- `GetChannelAsync` overloads
- Thumbnail to Stream response
- Paging for `GetCategoriesAsync` endpoint

## [1.2.0](https://www.nuget.org/packages/KickLib/1.2.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.1.1...v1.2.0)
### Added
- Support for the `v1/livestreams` API.
- Support for `UserIdentity` (badges) in `ChatMessageSentEvent` webhook payload
- Extended subscription webhook payload events with `ExpiresAt`
- Added `CancellationToken` support to all API methods.

### Changed
- `Api.Authorization.GetPublicKeyAsync()` no longer requires an access token.
- Reduced projects dependencies

---

## [1.1.1](https://www.nuget.org/packages/KickLib/1.1.1) - [diff](https://github.com/Bukk94/KickLib/compare/v1.1.0...v1.1.1)
### Fixed
- Deserialization issue with the `message_id` field in webhook events.

---

## [1.1.0](https://www.nuget.org/packages/KickLib/1.1.0) - [diff](https://github.com/Bukk94/KickLib/compare/v1.0.3...v1.1.0)
### Added
- App Access Token support.

### Changed
- Documentation improvements.

---

## [1.0.3](https://www.nuget.org/packages/KickLib/1.0.3) - [diff](https://github.com/Bukk94/KickLib/compare/v1.0.2...v1.0.3)
### Added
- Parameterless constructor for the `KickApi` class.
- `TokenChanged` events in `ApiSettings` for access/refresh token updates.

### Changed
- Improved User-Agent randomization for unofficial clients (legacy unofficial clients).

---

## [1.0.2](https://www.nuget.org/packages/KickLib/1.0.2) - [diff](https://github.com/Bukk94/KickLib/compare/v1.0.0...v1.0.2)
### Added
- Automatic access token refresh when expired (if refresh credentials are provided).
- Additional method overloads for improved usability.

---

## [1.0.0](https://www.nuget.org/packages/KickLib/1.0.0)
### Added
- Initial release of the official Kick API client.
