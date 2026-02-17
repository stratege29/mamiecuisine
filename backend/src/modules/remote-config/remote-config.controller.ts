import { Controller, Get } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse } from '@nestjs/swagger';
import { RemoteConfigService } from './remote-config.service';
import { Public } from '../auth/decorators';

@ApiTags('config')
@Controller('config')
export class RemoteConfigController {
  constructor(private readonly remoteConfigService: RemoteConfigService) {}

  @Get('remote')
  @Public()
  @ApiOperation({ summary: 'Get remote configuration' })
  @ApiResponse({ status: 200, description: 'Remote configuration retrieved successfully' })
  async getConfig() {
    return this.remoteConfigService.getConfig();
  }
}
