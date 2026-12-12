#!/bin/bash
# Sourced by the scripts that need the manual test copy of the game: sets U to it, the same on every PC.
# TF_USERCOPY wins; else the repo's local/Triforge_test. R must be the repo's root.
U=${TF_USERCOPY:-$R/local/Triforge_test}
