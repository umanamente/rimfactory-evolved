# QualityBuilder drone construction regression

Build the probe using .NET SDK 10, Release configuration. Use a fresh isolated RimWorld 1.7 install and a unique save-data folder. Enable Harmony, Core, RimFactory Evolved, the actual QualityBuilder package and a local probe mod containing CompatibilityProbe.dll.

Launch with `-quicktest -headless -compat-probe -quality` and an explicit `-savedatafolder`. The probe completes advanced drone research, creates an actual level-20 drone and human builders with skills 15 and 5, and checks the real construction work giver on a ready frame. With QualityBuilder, the level-20 drone must qualify for the skilled job, the two lower-skilled builders must remain recognized while the better drone is available, and a drone with construction disabled must remain ineligible.

For the autonomous scenario, also enable the Project RimFactory - Drones add-on and use `-qualityflight` instead of `-quality`. The probe places a construction drone station and a ready bed frame, applies the Excellent quality designation and observes genuine work assignment and construction over 3,600 ticks. Repeat without QualityBuilder as a control. The game writes results.txt under the specified save-data folder.
