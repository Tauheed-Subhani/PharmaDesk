using PharmaDesk.Models;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// A customer's address book. Every method takes the user id, so a customer
// can only ever see or change their OWN addresses.
public interface IAddressService
{
    Task<List<Address>> GetForUserAsync(string userId);
    Task<AddressFormViewModel?> GetFormAsync(int addressId, string userId);
    Task<Address?> GetOwnAsync(int addressId, string userId);
    Task CreateAsync(string userId, AddressFormViewModel form);
    Task<bool> UpdateAsync(string userId, AddressFormViewModel form);
    Task<bool> DeleteAsync(string userId, int addressId);
}
