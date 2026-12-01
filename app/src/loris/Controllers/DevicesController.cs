using System.ComponentModel;
using Loris.Auth;
using Loris.Contracts.Device;
using Loris.Controllers.Extensions;
using Loris.Models;
using Loris.OpenApi;
using Loris.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Loris.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ProducesUnauthenticated]
[ProducesSuccess]
public class DevicesController(IDeviceService deviceService) : ControllerBase
{
    protected readonly IDeviceService _service = deviceService;

    /// <summary>
    /// Get all devices
    /// </summary>
    /// <remarks>
    /// Fetches all devices with sensors and functions attached.
    /// </remarks>
    /// <param name="status">
    /// Optionally, filter by device status. Accepts unions.
    /// </param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DeviceDetailsResponse>>> GetAll(
        [DefaultValue(null)] [FromQuery] List<DeviceStatus> status,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ListDevicesAsync(status, ct));

    /// <summary>
    /// Get device by id
    /// </summary>
    /// <remarks>
    /// Fetches a device identified by its unique ID
    /// with definitions for sensors and functions attached.
    /// </remarks>
    [HttpGet("by-id/{id}")]
    [ProducesDeviceNotFound]
    public async Task<ActionResult<DeviceDetailsResponse>> GetById(Guid id, CancellationToken ct) =>
        this.ToActionResult(await _service.GetAsync(id, ct));

    /// <summary>
    /// Get device by devEui
    /// </summary>
    /// <remarks>
    /// Fetches a device identified by its unique LoraWAN devEUI address
    /// with definitions for sensors and functions attached.
    /// </remarks>
    [HttpGet("by-eui/{devEui}")]
    [ProducesDeviceNotFound]
    public async Task<ActionResult<DeviceDetailsResponse>> GetByEui(
        DevEui devEui,
        CancellationToken ct
    ) => this.ToActionResult(await _service.GetAsync(devEui, ct));

    /// <summary>
    /// Get device by name
    /// </summary>
    /// <remarks>
    /// Fetches a device identified by its unique friendly name
    /// with definitions for sensors and functions attached.
    /// </remarks>
    [HttpGet("by-name/{name}")]
    [ProducesDeviceNotFound]
    public async Task<ActionResult<DeviceDetailsResponse>> GetByName(
        string name,
        CancellationToken ct
    ) => this.ToActionResult(await _service.GetAsync(name, ct));

    /// <summary>
    /// Rename device by id
    /// </summary>
    /// <remarks>
    /// Renames a device identified by its unique ID.
    /// Returns the updated device only.
    /// </remarks>
    [HttpPatch("by-id/{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNameConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> RenameById(
        Guid id,
        [FromBody] RenameDeviceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.RenameAsync(id, request.NewFriendlyName, ct));

    /// <summary>
    /// Rename device by devEui
    /// </summary>
    /// <remarks>
    /// Renames a device identified by its unique LoraWAN devEUI address.
    /// Returns the updated device only.
    /// </remarks>
    [HttpPatch("by-eui/{devEui}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNameConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> RenameByEui(
        DevEui devEui,
        [FromBody] RenameDeviceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.RenameAsync(devEui, request.NewFriendlyName, ct));

    /// <summary>
    /// Rename device by name
    /// </summary>
    /// <remarks>
    /// Renames a device identified by its unique friendly name.
    /// Returns the updated device only.
    /// </remarks>
    [HttpPatch("by-name/{name}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNameConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> RenameByName(
        string name,
        [FromBody] RenameDeviceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.RenameAsync(name, request.NewFriendlyName, ct));

    /// <summary>
    /// Accept device by id
    /// </summary>
    /// <remarks>
    /// Accepts a device, forcing it to send reports instead of capabilities until disconnected.
    /// </remarks>
    [HttpPost("by-id/{id}/accept")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> AcceptById(Guid id, CancellationToken ct) =>
        this.ToActionResult(await _service.AcceptAsync(id, ct));

    /// <summary>
    /// Accept device by name
    /// </summary>
    /// <remarks>
    /// Accepts a device, forcing it to send reports instead of capabilities until disconnected.
    /// </remarks>
    [HttpPost("by-name/{name}/accept")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> AcceptByName(
        string name,
        CancellationToken ct
    ) => this.ToActionResult(await _service.AcceptAsync(name, ct));

    /// <summary>
    /// Accept device by devEui
    /// </summary>
    /// <remarks>
    /// Accepts a device, forcing it to send reports instead of capabilities until disconnected.
    /// </remarks>
    [HttpPost("by-eui/{devEui}/accept")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> AcceptByEui(
        DevEui devEui,
        CancellationToken ct
    ) => this.ToActionResult(await _service.AcceptAsync(devEui, ct));

    /// <summary>
    /// Ignore device by id
    /// </summary>
    /// <remarks>
    /// Marks the device as ignored in the application without affecting the device itself.
    /// </remarks>
    /// <param name="revert">
    /// If true, the device will be un-ignored.
    /// </param>
    [HttpPost("by-id/{id}/ignore")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> IgnoreById(
        Guid id,
        [DefaultValue(false)] [FromQuery] bool revert,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ToggleIgnoreAsync(id, ignore: !revert, ct));

    /// <summary>
    /// Ignore device by name
    /// </summary>
    /// <remarks>
    /// Marks the device as ignored in the application without affecting the device itself.
    /// </remarks>
    /// <param name="revert">
    /// If true, the device will be un-ignored.
    /// </param>
    [HttpPost("by-name/{name}/ignore")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> IgnoreByName(
        string name,
        [DefaultValue(false)] [FromQuery] bool revert,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ToggleIgnoreAsync(name, ignore: !revert, ct));

    /// <summary>
    /// Ignore device by devEui
    /// </summary>
    /// <remarks>
    /// Marks the device as ignored in the application without affecting the device itself.
    /// </remarks>
    /// <param name="revert">
    /// If true, the device will be un-ignored.
    /// </param>
    [HttpPost("by-eui/{devEui}/ignore")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> IgnoreByEui(
        DevEui devEui,
        [DefaultValue(false)] [FromQuery] bool revert,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ToggleIgnoreAsync(devEui, ignore: !revert, ct));

    /// <summary>
    /// Disconnect device by id
    /// </summary>
    /// <remarks>
    /// Disconnects a device, forcing it to send capabilities instead of reports until the next uplink.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be disconnected even if it is not accepted.
    /// </param>
    [HttpPost("by-id/{id}/disconnect")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> DisconnectById(
        Guid id,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DisconnectAsync(id, force, ct));

    /// <summary>
    /// Disconnect device by name
    /// </summary>
    /// <remarks>
    /// Disconnects a device, forcing it to send capabilities instead of reports until the next uplink.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be disconnected even if it is not accepted.
    /// </param>
    [HttpPost("by-name/{name}/disconnect")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> DisconnectByName(
        string name,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DisconnectAsync(name, force, ct));

    /// <summary>
    /// Disconnect device by devEui
    /// </summary>
    /// <remarks>
    /// Disconnects a device, forcing it to send capabilities instead of reports until the next uplink.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be disconnected even if it is not accepted. Note that this is the only Disconnect
    /// endpoint that tries to disconnect the device even if it is not in the database.
    /// This is because the device may have been accepted and then deleted/replaced without successfully disconnecting it.
    /// We can still schedule a downlink to disconnect the device using it's devEUI, even if it is not in the database.
    /// </param>
    [HttpPost("by-eui/{devEui}/disconnect")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceStateConflict]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> DisconnectByEui(
        DevEui devEui,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DisconnectAsync(devEui, force, ct));

    /// <summary>
    /// Replace device by id
    /// </summary>
    /// <remarks>
    /// Replaces a device identified by its unique id.
    /// For a replacement to be successful, the substitute device must have the same capabilities as the original device.
    /// The replacement device will inherit the original device's friendly name and will be accepted automatically.
    /// The substitute device must be in a PENDING state and not be ignored. The replacement will attempt to disconnect the original device, but
    /// the results of this operation are ignored. The replacement device will be accepted regardless of the original device's state.
    /// </remarks>
    [HttpPost("by-id/{id}/replace")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceReplaceConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> ReplaceById(
        Guid id,
        [FromBody] DeviceReplaceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ReplaceAsync(id, request, ct));

    /// <summary>
    /// Replace device by name
    /// </summary>
    /// <remarks>
    /// Replaces a device identified by its unique friendly name.
    /// For a replacement to be successful, the substitute device must have the same capabilities as the original device.
    /// The replacement device will inherit the original device's friendly name and will be accepted automatically.
    /// The substitute device must be in a PENDING state and not be ignored. The replacement will attempt to disconnect the original device, but
    /// the results of this operation are ignored. The replacement device will be accepted regardless of the original device's state.
    /// </remarks>
    [HttpPost("by-name/{name}/replace")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceReplaceConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> ReplaceByName(
        string name,
        [FromBody] DeviceReplaceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ReplaceAsync(name, request, ct));

    /// <summary>
    /// Replace device by devEui
    /// </summary>
    /// <remarks>
    /// Replaces a device identified by its unique LoraWAN devEUI address.
    /// For a replacement to be successful, the substitute device must have the same capabilities as the original device.
    /// The replacement device will inherit the original device's friendly name and will be accepted automatically.
    /// The substitute device must be in a PENDING state and not be ignored. The replacement will attempt to disconnect the original device, but
    /// the results of this operation are ignored. The replacement device will be accepted regardless of the original device's state.
    /// </remarks>
    [HttpPost("by-eui/{devEui}/replace")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesLoraWanGatewayErrors]
    [ProducesDeviceReplaceConflict]
    [ProducesDeviceNotFound]
    [ProducesBadRequest]
    [ProducesUnauthorized]
    public async Task<ActionResult<DeviceResponse>> ReplaceByEui(
        DevEui devEui,
        [FromBody] DeviceReplaceRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _service.ReplaceAsync(devEui, request, ct));

    /// <summary>
    /// Delete device by id
    /// </summary>
    /// <remarks>
    /// Deletes a device identified by its unique id.
    /// For a deletion to be successful, the device can't be in an ACTIVE state.
    /// If the device is ACTIVE, it must be disconnected first.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be deleted even if it is accepted.
    /// There will be a disconnect downlink scheduled for the device, but the results of this operation are ignored.
    /// </param>
    [HttpDelete("by-id/{deviceId}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    [ProducesDeviceStateConflict]
    public async Task<IActionResult> DeleteById(
        Guid deviceId,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DeleteAsync(deviceId, force, ct));

    /// <summary>
    /// Delete device by devEui
    /// </summary>
    /// <remarks>
    /// Deletes a device identified by its unique LoraWAN devEUI address.
    /// For a deletion to be successful, the device can't be in an ACTIVE state.
    /// If the device is ACTIVE, it must be disconnected first.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be deleted even if it is accepted.
    /// There will be a disconnect downlink scheduled for the device, but the results of this operation are ignored.
    /// </param>
    [HttpDelete("by-eui/{devEui}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    [ProducesDeviceStateConflict]
    public async Task<IActionResult> DeleteByEui(
        DevEui devEui,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DeleteAsync(devEui, force, ct));

    /// <summary>
    /// Delete device by name
    /// </summary>
    /// <remarks>
    /// Deletes a device identified by its unique friendly name.
    /// For a deletion to be successful, the device can't be in an ACTIVE state.
    /// If the device is ACTIVE, it must be disconnected first.
    /// </remarks>
    /// <param name="force">
    /// If true, the device will be deleted even if it is accepted.
    /// There will be a disconnect downlink scheduled for the device, but the results of this operation are ignored.
    /// </param>
    [HttpDelete("by-name/{name}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesDeviceNotFound]
    [ProducesUnauthorized]
    [ProducesDeviceStateConflict]
    public async Task<IActionResult> DeleteName(
        string name,
        [DefaultValue(false)] [FromQuery] bool force,
        CancellationToken ct
    ) => this.ToActionResult(await _service.DeleteAsync(name, force, ct));
}
