using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salonları yönetir. Bağlı oturumu olan salonun silinmesini engeller.
public class RoomService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms() => repository.GetRooms().Select(ToDto).ToArray();
    public LookupDto GetById(int id) => ToDto(GetRequired(id));

    public LookupDto Create(NameRequest request)
    {
        var name = ValidateUniqueName(0, request.Name);
        return ToDto(repository.AddRoom(name));
    }

    public LookupDto Update(int id, NameRequest request)
    {
        GetRequired(id);
        var room = new Room(id, ValidateUniqueName(id, request.Name));
        repository.UpdateRoom(room);
        return ToDto(room);
    }

    // Salona bağlı oturum varsa silme burada durdurulur (409). Kullanıcı önce oturumları
    // başka salona taşımalı veya silmelidir. Veritabanındaki yabancı anahtar ikinci güvencedir.
    public void Delete(int id)
    {
        var room = GetRequired(id);
        var sessionCount = repository.CountSessions(roomId: id);
        if (sessionCount > 0)
            throw new ConflictException($"{room.Name} salonunda {sessionCount} oturum var. Silmeden önce bu oturumları başka bir salona taşıyın veya silin.");
        repository.DeleteRoom(id);
    }

    private Room GetRequired(int id) => repository.GetRoom(id) ?? throw new KeyNotFoundException("Salon bulunamadı.");

    private string ValidateUniqueName(int id, string? value)
    {
        var name = InputRules.Name(value, "Salon adı");
        if (repository.GetRooms().Any(x => x.Id != id && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            throw new ConflictException($"{name} adında bir salon zaten var.");
        return name;
    }

    private static LookupDto ToDto(Room room) => new(room.Id, room.Name);
}
