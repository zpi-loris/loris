using System.Text.Json.Serialization;
using Loris.Automations.Actions.DeviceCall;
using Loris.Automations.Actions.Example;
using Loris.Automations.Actions.Http;

namespace Loris.Automations.Actions;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(ExampleActionDto), typeDiscriminator: ExampleActionDto.Discriminator)]
[JsonDerivedType(typeof(DeviceCallActionDto), typeDiscriminator: DeviceCallActionDto.Discriminator)]
[JsonDerivedType(
    typeof(HttpRequestActionDto),
    typeDiscriminator: HttpRequestActionDto.Discriminator
)]
public interface IActionDto : IAutomationBlock { }
