using System;

namespace webstie_BanSach.Services
{
    // Deliberately indistinguishable from a missing or deleted row.
    public sealed class OwnedResourceNotFoundException : Exception { }
}
