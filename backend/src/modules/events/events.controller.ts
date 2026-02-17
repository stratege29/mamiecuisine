import { Controller, Get, Post, Patch, Delete, Body, Param, Query, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth, ApiParam, ApiQuery } from '@nestjs/swagger';
import { EventsService } from './events.service';
import { ClaimEventDto } from './dto/claim-event.dto';
import { CreateEventDto } from './dto/create-event.dto';
import { UpdateEventDto } from './dto/update-event.dto';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';

@ApiTags('events')
@Controller('events')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class EventsController {
  constructor(private readonly eventsService: EventsService) {}

  @Get('active')
  @ApiOperation({ summary: 'Get active events with player progress' })
  @ApiResponse({ status: 200, description: 'Active events retrieved successfully' })
  async getActiveEvents(@CurrentUser() user: Player) {
    return this.eventsService.getActiveEvents(user.id);
  }

  @Post('claim')
  @ApiOperation({ summary: 'Claim an event reward' })
  @ApiResponse({ status: 201, description: 'Event reward claimed successfully' })
  @ApiResponse({ status: 400, description: 'Reward already claimed or insufficient progress' })
  async claimReward(@CurrentUser() user: Player, @Body() dto: ClaimEventDto) {
    return this.eventsService.claimReward(user.id, dto);
  }

  // ─── Admin Endpoints (Sprint 18) ──────────────────────────────────────

  @Post('admin/create')
  @ApiOperation({ summary: 'Create a new seasonal event (admin)' })
  @ApiResponse({ status: 201, description: 'Event created successfully' })
  @ApiResponse({ status: 400, description: 'Event key already exists or invalid data' })
  async createEvent(@Body() dto: CreateEventDto) {
    return this.eventsService.createEvent(dto);
  }

  @Post('admin/create-from-template')
  @ApiOperation({ summary: 'Create event from a predefined template (admin)' })
  @ApiResponse({ status: 201, description: 'Event created from template successfully' })
  @ApiResponse({ status: 400, description: 'Unknown template key or invalid overrides' })
  async createFromTemplate(
    @Body() body: { template_key: string; overrides?: Record<string, any> },
  ) {
    return this.eventsService.createFromTemplate(body.template_key, body.overrides || {});
  }

  @Patch('admin/:id')
  @ApiOperation({ summary: 'Update an existing event (admin)' })
  @ApiParam({ name: 'id', description: 'Event UUID' })
  @ApiResponse({ status: 200, description: 'Event updated successfully' })
  @ApiResponse({ status: 404, description: 'Event not found' })
  async updateEvent(@Param('id') id: string, @Body() dto: UpdateEventDto) {
    return this.eventsService.updateEvent(id, dto);
  }

  @Delete('admin/:id')
  @ApiOperation({ summary: 'Delete an event (admin)' })
  @ApiParam({ name: 'id', description: 'Event UUID' })
  @ApiResponse({ status: 200, description: 'Event deleted successfully' })
  @ApiResponse({ status: 404, description: 'Event not found' })
  async deleteEvent(@Param('id') id: string) {
    return this.eventsService.deleteEvent(id);
  }

  @Get('admin/expiring')
  @ApiOperation({ summary: 'Get events expiring within a time threshold (admin)' })
  @ApiQuery({ name: 'hours', description: 'Hours threshold', example: 24, required: false })
  @ApiResponse({ status: 200, description: 'Expiring events retrieved successfully' })
  async getExpiringSoon(@Query('hours') hours?: string) {
    const hoursThreshold = hours ? parseInt(hours, 10) : 24;
    return this.eventsService.getExpiringSoonEvents(hoursThreshold);
  }
}
