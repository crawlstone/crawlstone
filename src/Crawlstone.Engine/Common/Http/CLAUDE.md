# Traps: host and HTTP

## Host and HTTP

- `UseRouting()` stays after the error handling in `HttpConfiguration`. Before it, an error page answers 404.
- The Engine knows no sign-in and no page. What the pipeline needs of the dashboard comes through `IHostPages`, and the
  host's policies through `PostConfigure`: a plain `Configure` loses to whoever registers later.
- Outside Development cookies are `Secure`, so a plain-http request with an antiforgery token fails. `ProductionFixture`
  sends https.
- `deploy/Dockerfile` restores with the project files alone. What the SDK adds only when it sees sources, such as
  `blazor.web.js`, must be named in the project file, or it is missing in the image only.
- A failing health check logs an error at every probe. Answer an expected state yourself, as `StoppingProbe` does.
