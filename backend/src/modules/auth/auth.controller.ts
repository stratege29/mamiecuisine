import { Controller, Post, Put, Body, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth } from '@nestjs/swagger';
import { AuthService } from './auth.service';
import { LoginGuestDto, LoginSocialDto, LinkAccountDto } from './dto';
import { JwtAuthGuard } from './guards/jwt-auth.guard';
import { CurrentUser } from './decorators';
import { Player } from '@database/entities';

@ApiTags('auth')
@Controller('auth')
export class AuthController {
  constructor(private readonly authService: AuthService) {}

  @Post('login/guest')
  @ApiOperation({ summary: 'Login as guest player' })
  @ApiResponse({ status: 201, description: 'Guest player logged in successfully' })
  async loginGuest(@Body() dto: LoginGuestDto) {
    return this.authService.loginGuest(dto);
  }

  @Post('login/social')
  @ApiOperation({ summary: 'Login with social provider (Google/Facebook/Apple)' })
  @ApiResponse({ status: 201, description: 'Social player logged in successfully' })
  async loginSocial(@Body() dto: LoginSocialDto) {
    return this.authService.loginSocial(dto);
  }

  @Put('link-account')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Link guest account to social provider' })
  @ApiResponse({ status: 200, description: 'Account linked successfully' })
  @ApiResponse({ status: 400, description: 'Account already linked' })
  @ApiResponse({ status: 409, description: 'Social account already in use' })
  async linkAccount(@CurrentUser() user: Player, @Body() dto: LinkAccountDto) {
    return this.authService.linkAccount(user.id, dto);
  }
}
