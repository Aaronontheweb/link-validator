#### 0.5.3 December 25th 2026 ####

**Bug Fixes:**
- **Fixed false 404s from in-page anchor links** - a link that only carries a fragment or a query (`#install`, `?tab=cli`) was resolved against the page's directory instead of the page, so `#install` on `/docs/guide.html` was checked as `/docs/`. Sites with heading anchors or tables of contents got phantom folder URLs in the report, and `--strict` failed when the server had no index page for the folder ([#211](https://github.com/Aaronontheweb/link-validator/pull/211))
- **Retried requests now count against the in-flight limit** - external requests retried after a 429 or timeout weren't counted when they started, so the crawler could exceed `MaxInflightRequests`. Retries now wait like new URLs when the crawler is busy ([#208](https://github.com/Aaronontheweb/link-validator/pull/208))

#### 0.5.2 December 18th 2026 ####

**Updates:**
- **Akka.NET 1.6.0-beta10** - Upgraded Akka, Akka.TestKit, and Akka.TestKit.Xunit2 to 1.6.0-beta10

#### 0.5.1 October 3rd 2026 ####

**Bug Fixes:**
- **Fixed false-positive 404s on URLs with query strings** - link-validator was stripping query strings from every URL before crawling, so valid query-dependent links (e.g., YouTube playlist URLs like `https://www.youtube.com/playlist?list=...`) were reported as broken (`NotFound`/404) and failed `--strict` runs ([#190](https://github.com/Aaronontheweb/link-validator/issues/190), [#191](https://github.com/Aaronontheweb/link-validator/pull/191))
  - Queries are now preserved so the real URL is evaluated
  - Only client-side fragments (which are never sent to the server) are stripped
  - Fragment stripping now preserves percent-escapes and drops empty trailing query artifacts

#### 0.5.0 October 3rd 2026 ####

**New Features:**
- **Native AOT Single-File Binaries** - Rewrote the release pipeline to publish self-contained Native AOT binaries for linux-x64, linux-arm64, win-x64, and **osx-arm64 (Apple Silicon)** ([#187](https://github.com/Aaronontheweb/link-validator/pull/187))
  - No .NET runtime required to run the CLI
  - Uses per-architecture hosted runners since Native AOT cannot cross-compile ARM64 from an x64 host
  - macOS builds ship as `link-validator-macos-arm64`

**Bug Fixes:**
- **`--strict` Now Fails on Broken Internal Links** - Fixed so `--strict` exits non-zero when the crawl finds broken internal links, independent of `--diff` ([#188](https://github.com/Aaronontheweb/link-validator/pull/188))
  - Previously `--strict` only affected the exit code when `--diff` was also passed
  - External link failures are intentionally excluded so common crawler-blocking hosts don't break CI

**Dependencies:**
- Upgraded to Akka.NET 1.6 beta for Native AOT support ([#183](https://github.com/Aaronontheweb/link-validator/pull/183))
- Updated HtmlAgilityPack from 1.12.3 to 1.13.0 ([#175](https://github.com/Aaronontheweb/link-validator/pull/175))

#### 0.2.0 February 17th 2026 ####

**New Features:**
- **Authenticated Crawling** - Added `--cookie-file` option for validating links behind login pages ([#145](https://github.com/Aaronontheweb/link-validator/pull/145))
  - Accepts Netscape/Mozilla format cookie files (e.g. from `curl -c cookies.txt <url>`)
  - Handles curl's `#HttpOnly_` prefix convention for HttpOnly cookies
  - Cookies are shared across all crawler workers for consistent authenticated access
  - Enables CI/CD link validation for apps that require authentication

**Bug Fixes:**
- **Fixed Flaky E2E Test** - Removed external network dependency from end-to-end test that caused non-deterministic failures when `getakka.net` responded slowly ([#145](https://github.com/Aaronontheweb/link-validator/pull/145))

#### 0.1.2 September 5th 2025 ####

**Bug Fixes:**
- **Improved External Link Validation** - Fixed false positives for legitimate external sites with slow response times ([#80](https://github.com/Aaronontheweb/link-validator/pull/80))
  - External links that timeout now get retried using existing `--max-external-retries` and `--retry-delay-seconds` configuration
  - Prevents false positives for legitimate sites that are simply responding slowly
  - Maintains existing behavior for SSL errors and DNS failures (immediate failure, no retry)
  - Retry attempts are logged and respect maximum retry limits with jitter

**Dependencies:**
- Updated HtmlAgilityPack from 1.11.72 to 1.12.2 ([#77](https://github.com/Aaronontheweb/link-validator/pull/77))

#### 0.1.1 September 5th 2025 ####

**New Features:**
- **HTML Comment-Based Link Ignoring** - Added ability to exclude specific links from validation using HTML comments ([#70](https://github.com/Aaronontheweb/link-validator/pull/70))
  - Use `<!-- link-validator-ignore -->` to ignore the next link
  - Use `<!-- begin link-validator-ignore -->` / `<!-- end link-validator-ignore -->` to ignore blocks of links
  - Comments are case-insensitive and W3C compliant
  - Perfect for development URLs, local services, or intentionally broken example links

**Bug Fixes:**
- **Fixed External URL Processing** - External URLs now preserve their original scheme and port instead of being incorrectly modified to match the base URL ([#70](https://github.com/Aaronontheweb/link-validator/pull/70))
- **Install Script Improvements** - Fixed multiple issues with installation scripts ([#69](https://github.com/Aaronontheweb/link-validator/pull/69), [#68](https://github.com/Aaronontheweb/link-validator/pull/68))
  - Fixed bash script line endings (CRLF to LF conversion)
  - Fixed JSON parsing for single-line GitHub API responses
  - Fixed PowerShell PATH variable escaping syntax
  - Added .NET runtime requirement documentation and detection

**Documentation:**
- Added comprehensive documentation for HTML comment-based link ignoring feature
- Added Prerequisites section explaining .NET 9 Runtime requirement
- Simplified installation instructions with one-liner commands

#### 0.1.0 September 4th 2025 ####

**Initial Release**

LinkValidator is a fast, reliable CLI tool for crawling websites and validating both internal and external links. Built with Akka.NET for high-performance concurrent crawling.

**Features:**
- **Fast Concurrent Crawling** - Leverages Akka.NET actors for efficient parallel processing of websites
- **Smart External Link Handling** - Implements intelligent rate limiting with configurable retry policies for HTTP 429 responses
- **Comprehensive Reporting** - Generates detailed markdown reports of all discovered links and their status
- **Broken Link Tracking** - Tracks broken external links and provides detailed reporting on link status
- **Advanced Error Handling** - Properly handles HTTP status codes 400+ as errors while allowing redirects and other success responses
- **Link Graph Analysis** - Tracks relationships between pages to identify where broken links originate ([#32](https://github.com/Aaronontheweb/link-validator/pull/32))
- **CI/CD Ready** - Perfect for automated testing in build pipelines with strict mode and exit codes
- **Cross-Platform** - Single-file binaries for Windows, Linux, and macOS (Intel + Apple Silicon)
- **Flexible Configuration** - CLI flags and environment variables for easy customization

**Major Components:**
- **HTTP 429 Rate Limit Handling** - Automatically detects and respects `Retry-After` headers, with configurable fallback delays and jitter to prevent thundering herd issues ([#63](https://github.com/Aaronontheweb/link-validator/pull/63))
- **External Link Validation** - Comprehensive tracking and reporting of broken external URLs separate from internal site structure ([#62](https://github.com/Aaronontheweb/link-validator/pull/62))
- **Smart HTTP Status Code Handling** - Only treats HTTP status codes 400 and above as errors, properly handling redirects and other success responses ([#61](https://github.com/Aaronontheweb/link-validator/pull/61))
- **Release Infrastructure** - Complete release automation with configuration options and build system integration ([#64](https://github.com/Aaronontheweb/link-validator/pull/64))

**Installation:**
- Install scripts available for Windows PowerShell and Linux/macOS Bash
- Pre-built single-file binaries for all major platforms  
- Build from source with .NET 9 SDK

**Command Line Options:**
- `--url <URL>` - The website URL to crawl (required)
- `--output <PATH>` - Save sitemap report to file
- `--diff <PATH>` - Compare against previous sitemap file
- `--strict` - Return error code if broken links found
- `--max-external-retries <N>` - Max retries for external 429 responses (default: 3)
- `--retry-delay-seconds <N>` - Default retry delay when no Retry-After header present (default: 10)

**Environment Variable Support:**
- `LINK_VALIDATOR_MAX_EXTERNAL_RETRIES` - Configure max retry attempts
- `LINK_VALIDATOR_RETRY_DELAY_SECONDS` - Configure retry delay timing
