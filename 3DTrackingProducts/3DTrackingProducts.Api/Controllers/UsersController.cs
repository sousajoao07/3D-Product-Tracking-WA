using System;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Persistence;
using _3DTrackingProducts.Api.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace _3DTrackingProducts.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        public UsersController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAll()
        {
            var users = await _unitOfWork.Users.GetAll();

            return Ok(users);
        }

        [HttpGet("{email}")]
        public async Task<IActionResult> GetAll(string email)
        {
            var user = await _unitOfWork.Users.Find(u=>u.Email.Equals(email));

            return Ok(user);
        }

        [HttpDelete("{email}")]
        public async Task<IActionResult> Delete(string email)
        {
            var user = await _unitOfWork.Users.SingleOrDefault(u => u.Email == email);

            if(user == null)
            {
                return NotFound("The user does not exist");
            }

            _unitOfWork.Users.Remove(user); //TODO: change for awaitable

            return Ok();
        }
    }
}

