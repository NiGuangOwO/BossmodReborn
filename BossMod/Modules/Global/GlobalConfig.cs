namespace BossMod.Global;

[ConfigKey("modules.global")]
[ConfigDisplay(Name = "通用", Order = 99, Parent = typeof(ModuleConfig))]
public sealed class GlobalConfig() : ConfigNode();
