# Preserved cold-start capture attempt

The final 2026-11-18 delivery build opened all twenty pointer routes and produced twenty opening and two selected-state PNGs. The capture assertion then failed because the browser logged three Emscripten dependency-wait diagnostics during initial WebAssembly instantiation:

`still waiting on run dependencies:` / `dependency: wasm-instantiate` / `(end of list)`.

This attempt is not certified as error-free. Its images are preserved, and a clean startup/capture retry is required. No Unity source or game behavior was changed in response to the load-wait diagnostics. The original capture harness did not retain the full browser log on failure; the harness now saves raw messages/errors before its assertion.
