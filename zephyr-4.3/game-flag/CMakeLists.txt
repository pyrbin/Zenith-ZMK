# The left half holds the layers; the right half has none.
if(NOT CONFIG_ZMK_SPLIT OR CONFIG_ZMK_SPLIT_ROLE_CENTRAL)
  zephyr_library()
  zephyr_library_sources(game_flag.c)
  zephyr_library_include_directories(${CMAKE_SOURCE_DIR}/include)
endif()
