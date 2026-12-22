How do I change the recipe of a weapon?

Every weapon has its own section in the config file and on the F6 page, for example `Recipe - Whip_V3`, with the crafting station, the station level, the amount and the resources. Write the resources with their prefab names, like `LeatherScraps:10:5, Resin:2:1`: name, amount to craft, amount for the first upgrade (later upgrades cost two and four times that, the metal of the rank always the same). The change counts at once. On a server only an admin can change it, and everybody gets the admin's recipe.

A material is missing in the game? Its name is not a prefab name the game knows: the recipe is made without it, and `BepInEx/LogOutput.log` says which one.
