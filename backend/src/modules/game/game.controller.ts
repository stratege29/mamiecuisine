import { Controller, Post, Body, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth } from '@nestjs/swagger';
import { GameService } from './game.service';
import { StartGameDto, EndGameDto, EndMamieDto } from './dto';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';

@ApiTags('game')
@Controller('game')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class GameController {
  constructor(private readonly gameService: GameService) {}

  @Post('start')
  @ApiOperation({ summary: 'Start a new game session' })
  @ApiResponse({ status: 201, description: 'Game session started successfully' })
  @ApiResponse({ status: 400, description: 'Level not unlocked' })
  async startGame(@CurrentUser() user: Player, @Body() dto: StartGameDto) {
    return this.gameService.startGame(user.id, dto);
  }

  @Post('end')
  @ApiOperation({ summary: 'End a game session and update player stats' })
  @ApiResponse({ status: 201, description: 'Game session ended successfully' })
  @ApiResponse({ status: 404, description: 'Game session not found' })
  async endGame(@CurrentUser() user: Player, @Body() dto: EndGameDto) {
    return this.gameService.endGame(user.id, dto);
  }

  @Post('end-mamie')
  @ApiOperation({ summary: 'End a Mamie challenge session' })
  @ApiResponse({ status: 201, description: 'Mamie challenge ended successfully' })
  @ApiResponse({ status: 404, description: 'Game session not found' })
  async endMamie(@CurrentUser() user: Player, @Body() dto: EndMamieDto) {
    return this.gameService.endMamie(user.id, dto);
  }
}
