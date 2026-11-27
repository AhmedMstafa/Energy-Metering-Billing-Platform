using EnergyMetering.Domain.Entities;

namespace EnergyMetering.Application.Common.Interfaces;

public interface ICsvExportService
{
    byte[] ExportBilling(IEnumerable<Invoice> invoices);
}
