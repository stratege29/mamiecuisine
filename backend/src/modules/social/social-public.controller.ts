import { Controller, Get, Query, Res } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiQuery, ApiResponse } from '@nestjs/swagger';
import { Response } from 'express';
import { SocialService } from './social.service';

@ApiTags('social-public')
@Controller('share')
export class SocialPublicController {
  constructor(private readonly socialService: SocialService) {}

  @Get('invite')
  @ApiOperation({ summary: 'Open Graph preview page for shared invitation links' })
  @ApiQuery({ name: 'code', required: true, description: 'Friend invite code' })
  @ApiResponse({ status: 200, description: 'HTML page with OG meta tags' })
  async invitePreview(
    @Query('code') code: string,
    @Res() res: Response,
  ) {
    const appLink =
      process.env.APP_LINK ||
      'https://play.google.com/store/apps/details?id=com.mamiecuisine.game';
    const ogImage =
      process.env.OG_IMAGE_URL ||
      'https://mamiecuisine.com/assets/og-invite.png';

    let inviterName = 'Un ami';
    try {
      const inviter = await this.socialService.resolveInviteCode(code);
      inviterName = inviter.inviter_name || 'Un ami';
    } catch {
      // Use default name if code is invalid
    }

    const title = `${inviterName} t'invite sur Mamie Cuisine !`;
    const description =
      'Rejoins Mamie dans sa cuisine africaine ! Cuisine des plats delicieux et defie tes amis.';

    const html = `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <meta property="og:title" content="${escapeHtml(title)}">
  <meta property="og:description" content="${escapeHtml(description)}">
  <meta property="og:image" content="${escapeHtml(ogImage)}">
  <meta property="og:type" content="website">
  <meta property="og:url" content="${escapeHtml(appLink)}?invite=${escapeHtml(code)}">
  <meta property="og:site_name" content="Mamie Cuisine">
  <meta name="twitter:card" content="summary_large_image">
  <meta name="twitter:title" content="${escapeHtml(title)}">
  <meta name="twitter:description" content="${escapeHtml(description)}">
  <meta name="twitter:image" content="${escapeHtml(ogImage)}">
  <meta http-equiv="refresh" content="0;url=${escapeHtml(appLink)}?invite=${escapeHtml(code)}">
  <title>${escapeHtml(title)}</title>
</head>
<body>
  <p>Redirection vers Mamie Cuisine...</p>
  <p><a href="${escapeHtml(appLink)}?invite=${escapeHtml(code)}">Cliquez ici si la redirection ne fonctionne pas</a></p>
</body>
</html>`;

    res.setHeader('Content-Type', 'text/html; charset=utf-8');
    res.setHeader('Cache-Control', 'public, max-age=3600');
    res.send(html);
  }

  @Get('victory')
  @ApiOperation({ summary: 'Open Graph preview for shared victory' })
  @ApiQuery({ name: 'dish', required: false })
  @ApiQuery({ name: 'score', required: false })
  @ApiQuery({ name: 'stars', required: false })
  @ApiResponse({ status: 200, description: 'HTML page with OG meta tags' })
  async victoryPreview(
    @Query('dish') dish: string,
    @Query('score') score: string,
    @Query('stars') stars: string,
    @Res() res: Response,
  ) {
    const appLink =
      process.env.APP_LINK ||
      'https://play.google.com/store/apps/details?id=com.mamiecuisine.game';
    const ogImage =
      process.env.OG_IMAGE_URL ||
      'https://mamiecuisine.com/assets/og-victory.png';

    const dishName = dish || 'un plat';
    const starCount = parseInt(stars || '0', 10);
    const starEmojis = '⭐'.repeat(Math.min(starCount, 3));

    const title = `J'ai cuisine un(e) ${dishName} ! ${starEmojis}`;
    const description = `Score : ${score || '0'} points. Tu peux faire mieux ? Telecharge Mamie Cuisine !`;

    const html = `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <meta property="og:title" content="${escapeHtml(title)}">
  <meta property="og:description" content="${escapeHtml(description)}">
  <meta property="og:image" content="${escapeHtml(ogImage)}">
  <meta property="og:type" content="website">
  <meta property="og:url" content="${escapeHtml(appLink)}">
  <meta property="og:site_name" content="Mamie Cuisine">
  <meta name="twitter:card" content="summary_large_image">
  <meta name="twitter:title" content="${escapeHtml(title)}">
  <meta name="twitter:description" content="${escapeHtml(description)}">
  <meta name="twitter:image" content="${escapeHtml(ogImage)}">
  <meta http-equiv="refresh" content="0;url=${escapeHtml(appLink)}">
  <title>${escapeHtml(title)}</title>
</head>
<body>
  <p>Redirection vers Mamie Cuisine...</p>
  <p><a href="${escapeHtml(appLink)}">Cliquez ici si la redirection ne fonctionne pas</a></p>
</body>
</html>`;

    res.setHeader('Content-Type', 'text/html; charset=utf-8');
    res.setHeader('Cache-Control', 'public, max-age=3600');
    res.send(html);
  }
}

function escapeHtml(str: string): string {
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}
