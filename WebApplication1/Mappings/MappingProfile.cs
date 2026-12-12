using AutoMapper;
using EmployeeApi.DTOs;
using EmployeeApi.Entities;

namespace EmployeeApi.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<CreateEmployeeDto, Employee>();
        CreateMap<UpdateEmployeeDto, Employee>();
        CreateMap<Employee, GetEmployeeDto>();
    }
}
