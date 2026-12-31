@echo off
setlocal
cd ../../

rem Forge-Change-Start: engine 298.0.5 crashes a locally run client while sandboxed. Only connect this client to your own server.
set ROBUST_DISABLE_SANDBOX=1
rem Forge-Change-End

call dotnet run --project Content.Client --no-build %*

pause
