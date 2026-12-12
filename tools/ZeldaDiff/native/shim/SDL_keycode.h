// Minimal stand-in for SDL_keycode.h: the reference config.h only needs these two type
// names for a prototype that the headless build never calls.
#pragma once
typedef int SDL_Keycode;
typedef int SDL_Keymod;
