namespace ProviderOptimizer.Domain;

/// <summary>
/// Entidad de dominio: proveedor de asistencia (grúa, batería, cerrajería, etc.).
///
/// Es un modelo "rico": los setters son privados y el estado solo cambia a través de
/// métodos de negocio (<see cref="Reserve"/>), de modo que las invariantes se validan
/// siempre en un único lugar.
/// </summary>
public sealed class Provider
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string[] AssistanceTypes { get; private set; } = [];
    public bool IsActive { get; private set; }
    public bool IsAvailable { get; private set; }
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }
    public double Rating { get; private set; }

    /// <summary>Cantidad de servicios simultáneos que aún puede atender.</summary>
    public int Capacity { get; private set; }
    public int Version { get; private set; }

    private Provider() { }

   public Provider(Guid id, string name, string[] assistanceTypes, bool isActive,
        bool isAvailable, double latitude, double longitude, double rating, int capacity)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Provider id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));
        if (rating is < 0 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating));
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));

        Id = id;
        Name = name;
        AssistanceTypes = assistanceTypes ?? [];
        IsActive = isActive;
        IsAvailable = isAvailable;
        Latitude = latitude;
        Longitude = longitude;
        Rating = rating;
        Capacity = capacity;
    }

    public bool Supports(string assistanceType) =>
        AssistanceTypes.Any(x => x.Equals(assistanceType, StringComparison.OrdinalIgnoreCase));

    public void Reserve()
    {
        if (!IsActive || !IsAvailable || Capacity <= 0)
            throw new InvalidOperationException("Provider is no longer available.");

        Capacity--;
        if (Capacity == 0)
            IsAvailable = false;

        Version++;
    }
}
