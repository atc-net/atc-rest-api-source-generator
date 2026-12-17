// ReSharper disable CheckNamespace
namespace MontaPartner.ApiClient.Generated.Charges.Models;

/// <summary>
/// `id` is required through Monta.overlay.yaml (the specification leaves it optional), so the generated Id is a long
/// that implements IEntity.Id as it is.
/// </summary>
public partial record Charge : IEntity;