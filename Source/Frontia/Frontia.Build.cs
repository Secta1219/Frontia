// Copyright Epic Games, Inc. All Rights Reserved.

using UnrealBuildTool;

public class Frontia : ModuleRules
{
	public Frontia(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		PublicDependencyModuleNames.AddRange(new string[] {
			"Core",
			"CoreUObject",
			"Engine",
			"InputCore",
			"EnhancedInput",
			"AIModule",
			"StateTreeModule",
			"GameplayStateTreeModule",
			"UMG",
			"Slate"
		});

		PrivateDependencyModuleNames.AddRange(new string[] { });

		PublicIncludePaths.AddRange(new string[] {
			"Frontia",
			"Frontia/Variant_Platforming",
			"Frontia/Variant_Platforming/Animation",
			"Frontia/Variant_Combat",
			"Frontia/Variant_Combat/AI",
			"Frontia/Variant_Combat/Animation",
			"Frontia/Variant_Combat/Gameplay",
			"Frontia/Variant_Combat/Interfaces",
			"Frontia/Variant_Combat/UI",
			"Frontia/Variant_SideScrolling",
			"Frontia/Variant_SideScrolling/AI",
			"Frontia/Variant_SideScrolling/Gameplay",
			"Frontia/Variant_SideScrolling/Interfaces",
			"Frontia/Variant_SideScrolling/UI"
		});

		// Uncomment if you are using Slate UI
		// PrivateDependencyModuleNames.AddRange(new string[] { "Slate", "SlateCore" });

		// Uncomment if you are using online features
		// PrivateDependencyModuleNames.Add("OnlineSubsystem");

		// To include OnlineSubsystemSteam, add it to the plugins section in your uproject file with the Enabled attribute set to true
	}
}
