# ELITEShaderTool


-- EXPERIMENTAL FEATURES -- 

Get the ScreenTexture
In the JSON file, add: 

"IsScreenShader" : true 

to the file, and the tool will treat the texture binded to the register s0 as a screen shader!

--- KNOWN CRASHES, BUGS, CONCERNS ---

UNDERSTAND THAT THIS IS REALLY BROKEN AND WILL BE UPDATED TO BE FIXED. 

Crashes when rebuilding/reloading the mod after using screen-based textues. Should not crash if you left the world without a screen-based shader being applied
Can reset wierdly or not at all, and begins stacking or giving wierd outputs after updating the shader. Not sure whats causing this as there have been times where it works completely fine. This does kinda remove the whole live editing thing this tool does though atm :(

I will fix these asap, just getting this version public so that it exists.
