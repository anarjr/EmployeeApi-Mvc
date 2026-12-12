using AutoMapper;
using EmployeeApi.Data;
using EmployeeApi.DTOs;
using EmployeeApi.Entities;
using EmployeeApi.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeApi.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;

    public EmployeeService(AppDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<GetEmployeeDto> CreateAsync(CreateEmployeeDto employeeDto)
    {
        var employee = _mapper.Map<Employee>(employeeDto);
        await _dbContext.Employees.AddAsync(employee);
        await _dbContext.SaveChangesAsync();

        return _mapper.Map<GetEmployeeDto>(employee);
    }

    public async Task<GetEmployeeDto?> UpdateAsync(int id, UpdateEmployeeDto employeeDto)
    {
        var employee = await _dbContext.Employees.FindAsync(id);
        if (employee is null)
        {
            return null;
        }

        _mapper.Map(employeeDto, employee);
        await _dbContext.SaveChangesAsync();

        return _mapper.Map<GetEmployeeDto>(employee);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var employee = await _dbContext.Employees.FindAsync(id);
        if (employee is null)
        {
            return false;
        }

        _dbContext.Employees.Remove(employee);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<List<GetEmployeeDto>> GetAllAsync()
    {
        var employees = await _dbContext.Employees
            .OrderBy(employee => employee.Id)
            .ToListAsync();

        return _mapper.Map<List<GetEmployeeDto>>(employees);
    }

    public async Task<GetEmployeeDto?> GetByIdAsync(int id)
    {
        var employee = await _dbContext.Employees.FindAsync(id);
        return employee is null ? null : _mapper.Map<GetEmployeeDto>(employee);
    }

    public async Task<IReadOnlyList<GetEmployeeDto>> SearchAsync(string term)
    {
        var employees = await _dbContext.Employees
            .Where(employee => employee.FullName.Contains(term) || employee.Email.Contains(term))
            .ToListAsync();

        return _mapper.Map<List<GetEmployeeDto>>(employees);
    }

    public async Task<IReadOnlyList<GetEmployeeDto>> FilterByAgeAsync(int minAge, int maxAge)
    {
        var employees = await _dbContext.Employees
            .Where(employee => employee.Age >= minAge && employee.Age <= maxAge)
            .ToListAsync();

        return _mapper.Map<List<GetEmployeeDto>>(employees);
    }
}
