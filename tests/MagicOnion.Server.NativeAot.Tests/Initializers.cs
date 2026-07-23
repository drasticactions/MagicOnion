using MagicOnion.Client;
using MagicOnion.Server;

namespace MagicOnion.Server.NativeAot.Tests;

[MagicOnionServerGeneration]
partial class MagicOnionServerGeneratedInitializer;

[MagicOnionClientGeneration(typeof(IAotUnaryService))]
partial class MagicOnionClientGeneratedInitializer;
