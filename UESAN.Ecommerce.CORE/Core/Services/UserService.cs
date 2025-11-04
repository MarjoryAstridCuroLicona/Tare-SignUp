using UESAN.Ecommerce.CORE.Core.DTOs;
using UESAN.Ecommerce.CORE.Core.Entities;
using UESAN.Ecommerce.CORE.Core.Interfaces;

namespace UESAN.Ecommerce.CORE.Core.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IJWTService _jWTService;

        public UserService(IUserRepository userRepository, IJWTService jWTService)
        {
            _userRepository = userRepository;
            _jWTService = jWTService;
        }

        public async Task<UserDTO?> SignIn(string email, string password)
        {
            var user = await _userRepository.SignIn(email, password);
            if (user == null) return null;
            var token = _jWTService.GenerateJWToken(user);
            return new UserDTO
            {
                Id = user.Id,
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Token = token
            };
        }

        public async Task<UserDTO?> SignUp(SignUpRequestDTO signUpRequestDTO)
        {
            if (signUpRequestDTO == null || string.IsNullOrWhiteSpace(signUpRequestDTO.Email) || string.IsNullOrWhiteSpace(signUpRequestDTO.Password))
                return null;

            // check duplicate
            var existing = await _userRepository.GetByEmail(signUpRequestDTO.Email);
            if (existing != null) return null;

            // Normalize Type to a single uppercase character expected by DB (e.g. 'A' or 'U')
            string typeValue = "U";
            if (!string.IsNullOrWhiteSpace(signUpRequestDTO.Type))
            {
                var trimmed = signUpRequestDTO.Type.Trim();
                if (trimmed.Length > 0)
                    typeValue = trimmed.Substring(0, 1).ToUpperInvariant();
            }

            var user = new User
            {
                FirstName = signUpRequestDTO.FirstName,
                LastName = signUpRequestDTO.LastName,
                DateOfBirth = signUpRequestDTO.DateOfBirth,
                Country = signUpRequestDTO.Country,
                Address = signUpRequestDTO.Address,
                Email = signUpRequestDTO.Email,
                Password = BCrypt.Net.BCrypt.HashPassword(signUpRequestDTO.Password),
                Type = typeValue
            };

            var id = await _userRepository.SignUp(user);
            if (id <= 0) return null;

            var created = await _userRepository.GetByEmail(user.Email);
            if (created == null) return null;

            var token = _jWTService.GenerateJWToken(created);

            return new UserDTO
            {
                Id = created.Id,
                FirstName = created.FirstName ?? string.Empty,
                LastName = created.LastName ?? string.Empty,
                Email = created.Email ?? string.Empty,
                Token = token
            };
        }
    }
}
