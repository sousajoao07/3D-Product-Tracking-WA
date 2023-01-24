using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;

namespace _3DTrackingProducts.Api.Persistence.Repositories
{
    public class RoomRepository : Repository<Room>, IRoomRepository
    {
        public RoomRepository(ApplicationDbContext context) : base(context) { }

        public async Task<bool> AddRoom(Room room)
        {
            await Add(room);
            return await Save();
        }

        public async Task<bool> DeleteRoom(Guid id)
        {
            Room? room = await getRoomById(id);
            if(room == null)
            {
                return false;
            }
            await Remove(room);
            return await Save();
        }

        public async Task<List<Room>> getAllRooms()
        {
            List<Room> rooms = (List<Room>) await GetAll();
            if(rooms == null)
            {
                rooms = new List<Room>();
            }
            return rooms;
        }

        public async Task<Room?> getRoomById(Guid id)
        {
            return await SingleOrDefault(r => r.id == id);
        }

        public async Task<Room?> getRoomByIPAddress(string ipAddress)
        {
            return await SingleOrDefault(r => r.ipAddressAntenna1 == ipAddress || r.ipAddressAntenna2 == ipAddress);
        }

        public async Task<bool> UpdateRoom(Guid id, Room room)
        {
            Room? roomToUpdate = await getRoomById(id);
            
            if(roomToUpdate == null)
            {
                return false;
            }

            roomToUpdate.roomLength = room.roomLength;
            roomToUpdate.roomWidth = room.roomWidth;
            roomToUpdate.ipAddressAntenna1 = room.ipAddressAntenna1;
            roomToUpdate.ipAddressAntenna2 = room.ipAddressAntenna2;
            roomToUpdate.antenna1XPosition = room.antenna1XPosition;
            roomToUpdate.antenna2XPosition = room.antenna2XPosition;
            roomToUpdate.image = room.image;

            return await Save();
        }
    }
}
