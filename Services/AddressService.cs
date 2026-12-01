using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

public class AddressService : IAddressService
{
    private readonly IRepository<Address> _addresses;

    public AddressService(IRepository<Address> addresses)
    {
        _addresses = addresses;
    }

    public async Task<List<Address>> GetForUserAsync(string userId)
    {
        var list = await _addresses.FindAsync(a => a.UserId == userId);
        return list.OrderBy(a => a.Id).ToList();
    }

    // Returns the address only if it belongs to this user, otherwise null
    public async Task<Address?> GetOwnAsync(int addressId, string userId)
    {
        var address = await _addresses.GetByIdAsync(addressId);
        if (address == null || address.UserId != userId) return null;
        return address;
    }

    public async Task<AddressFormViewModel?> GetFormAsync(int addressId, string userId)
    {
        var a = await GetOwnAsync(addressId, userId);
        if (a == null) return null;

        return new AddressFormViewModel
        {
            Id = a.Id,
            FullName = a.FullName,
            Phone = a.Phone,
            Line1 = a.Line1,
            Line2 = a.Line2,
            City = a.City,
            Province = a.Province,
            PostalCode = a.PostalCode
        };
    }

    public async Task CreateAsync(string userId, AddressFormViewModel form)
    {
        var address = new Address { UserId = userId };
        CopyFields(form, address);

        await _addresses.AddAsync(address);
        await _addresses.SaveAsync();
    }

    public async Task<bool> UpdateAsync(string userId, AddressFormViewModel form)
    {
        var address = await GetOwnAsync(form.Id, userId);
        if (address == null) return false;

        CopyFields(form, address);
        _addresses.Update(address);
        await _addresses.SaveAsync();
        return true;
    }

    // Old orders keep their own COPY of the address, so deleting is safe
    public async Task<bool> DeleteAsync(string userId, int addressId)
    {
        var address = await GetOwnAsync(addressId, userId);
        if (address == null) return false;

        _addresses.Remove(address);
        await _addresses.SaveAsync();
        return true;
    }

    private static void CopyFields(AddressFormViewModel form, Address address)
    {
        address.FullName = form.FullName.Trim();
        address.Phone = form.Phone.Trim();
        address.Line1 = form.Line1.Trim();
        address.Line2 = string.IsNullOrWhiteSpace(form.Line2) ? null : form.Line2.Trim();
        address.City = form.City.Trim();
        address.Province = form.Province;
        address.PostalCode = form.PostalCode.Trim();
    }
}
