using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _3DTrackingProductsTests.Services
{
    public class RoomServiceTests
    {
        private async Task<ApplicationDbContext> GetApplicationDbContextAsync()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).Options;
            var _context = new ApplicationDbContext(options);
            _context.Database.EnsureCreated();
            if (await _context.Tags.CountAsync() <= 0)
            {

                for (var i = 0; i < 10; i++)
                {
                    int width = new Random().Next(0, 10);
                    int length = new Random().Next(0, 10);
                    int antena1X = new Random().Next(0, 10);
                    int antena2X = new Random().Next(0, 10);
                    string ipAddress1 = $"000.000.0.{i}";
                    string ipAddress2 = $"000.000.1.{i}";
                    _context.Rooms.Add(
                        new Room
                        {
                            roomWidth = width,
                            roomLength = length,
                            ipAddressAntenna1 = ipAddress1,
                            ipAddressAntenna2 = ipAddress2,
                            antenna1XPosition = antena1X,
                            antenna2XPosition = antena2X
                        }
                    );
                }

                await _context.SaveChangesAsync();
            }

            return _context;
        }

        private ApplicationDbContext GetEmptyDatabaseApplicationDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).Options;
            var _context = new ApplicationDbContext(options);
            _context.Database.EnsureCreated();
            return _context;
        }

        [Fact]
        public async void GetAllRooms_returnsList_WhenDataFound()
        {
            var dbContext = await GetApplicationDbContextAsync();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.getAllRooms();

            result.Should().NotBeNull();
            result.Should().BeAssignableTo<List<Room>>();
            result.As<List<Room>>().Should().NotBeEmpty();
        }

        [Fact]
        public async void GetAllRooms_returnsEmptyList_WhenDataNotFound()
        {
            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.getAllRooms();

            result.Should().NotBeNull();
            result.Should().BeAssignableTo<List<Room>>();
            result.As<List<Room>>().Should().BeEmpty();
        }

        [Fact]
        public async void GetRoomById_returnsRoom_WhenDataFound()
        {
    
            var dbContext = await GetApplicationDbContextAsync();
            var service = new UnitOfWork(dbContext).Rooms;
            List<Room> rooms = await service.getAllRooms();

            var result = await service.getRoomById(rooms.First().id);

            result.Should().NotBeNull();
            result.Should().BeAssignableTo<Room>();
          
        }

        [Fact]
        public async void GetRoomById_returnsNull_WhenDataNotFound()
        {

            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.getRoomById(Guid.Empty);

            result.Should().BeNull();

        }

        [Fact]
        public async void GetRoomByIPAddress_returnsRoom_WhenDataFound()
        {
            string ipAddress = "000.000.0.1";
            var dbContext = await GetApplicationDbContextAsync();
            var service = new UnitOfWork(dbContext).Rooms;
            

            var result = await service.getRoomByIPAddress(ipAddress);

            result.Should().NotBeNull();
            result.Should().BeAssignableTo<Room>();

        }

        [Fact]
        public async void GetRoomByIPAddress_returnsNull_WhenDataNotFound()
        {
            string ipAddress = "000.000.0.1";
            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;


            var result = await service.getRoomByIPAddress(ipAddress);

            result.Should().BeNull();

        }

        [Fact]
        public async void AddRoom_returnsTrue_WhenRoomAdded()
        {
            string ipAddress = "1.0.0.1";
            Room room = new Room { 
                ipAddressAntenna1 = ipAddress,
                ipAddressAntenna2 = ipAddress,
            };
            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.AddRoom(room);

            result.Should().BeTrue();

            var resultSearch = await service.getRoomByIPAddress(ipAddress);

            resultSearch.Should().NotBeNull();
            resultSearch.Should().BeAssignableTo<Room>();

        }

        [Fact]
        public async void UpdateRoom_returnsTrue_WhenRoomUpdated()
        {
            string ipAddress = "1.0.0.1";
            Room roomUpdate = new Room {
                ipAddressAntenna1 = ipAddress,
                ipAddressAntenna2 = ipAddress
            };
            var dbContext = await GetApplicationDbContextAsync();
            var service = new UnitOfWork(dbContext).Rooms;
            List<Room> rooms = await service.getAllRooms();
            Guid id = rooms.First().id;

            rooms.First().ipAddressAntenna1.Should().NotBe(ipAddress);

            var result = await service.UpdateRoom(id, roomUpdate);

            result.Should().BeTrue();

            var resultSearch = await service.getRoomById(id);

            resultSearch.Should().NotBeNull();
            resultSearch.Should().BeAssignableTo<Room>();
            resultSearch.As<Room>().ipAddressAntenna1.Should().Be(ipAddress);

        }

        [Fact]
        public async void UpdateRoom_returnsFalse_WhenRoomDoesntExist()
        {
            string ipAddress = "1.0.0.1";
            Room roomUpdate = new Room
            {
                ipAddressAntenna1 = ipAddress,
                ipAddressAntenna2 = ipAddress
            };
            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.UpdateRoom(Guid.NewGuid(), roomUpdate);

            result.Should().BeFalse();

        }

        [Fact]
        public async void DeleteRoom_returnsTrue_WhenRoomDeleted()
        {
           
            var dbContext = await GetApplicationDbContextAsync();
            var service = new UnitOfWork(dbContext).Rooms;
            List<Room> rooms = await service.getAllRooms();
            Guid id = rooms.First().id;

            var result = await service.DeleteRoom(id);

            result.Should().BeTrue();

            var resultSearch = await service.getRoomById(id);

            resultSearch.Should().BeNull();

        }

        [Fact]
        public async void DeleteRoom_returnsFalse_WhenRoomDoesntExist()
        {
           
            var dbContext = GetEmptyDatabaseApplicationDbContext();
            var service = new UnitOfWork(dbContext).Rooms;

            var result = await service.DeleteRoom(Guid.NewGuid());

            result.Should().BeFalse();

        }
    }
}
