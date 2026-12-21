using System.Threading.Tasks;
using Soenneker.Vtracer.Util.Commands;
using Soenneker.Vtracer.Util.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Vtracer.Util.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class VtracerUtilTests : HostedUnitTest
{
    private readonly IVtracerUtil _util;

    public VtracerUtilTests(Host host) : base(host)
    {
        _util = Resolve<IVtracerUtil>(true);
    }

    [Test]
    public async Task Command_preserves_live_views_and_quotes_trailing_backslashes()
    {
        var command = new VtracerCommand();
        await Assert.That(command.ToString()).IsEqualTo(string.Empty);
        var arguments = command.Arguments;
        var options = command.Options;
        command.AddOption("input", "a b\\").AddArgument("x\"y").AddArgument("");
        await Assert.That(options.Count).IsEqualTo(1);
        await Assert.That(arguments.Count).IsEqualTo(2);
        await Assert.That(command.ToString()).IsEqualTo("--input \"a b\\\\\" \"x\\\"y\" \"\"");
    }
}
